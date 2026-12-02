using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.Configuration.Exporting;
using vectorapp.Exporting;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Abp.UI;
using vectorapp.Storage;
using System.Globalization;

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_Assets)]
public class AssetsAppService(

                IRepository<Asset, Guid> assetRepository

                    , IAssetsExcelExporter assetsExcelExporter

                , ITempFileCacheManager tempFileCacheManager
                , IBinaryObjectManager binaryObjectManager

                )
             : vectorappAppServiceBase, IAssetsAppService
{

    private readonly IRepository<Asset, Guid> _assetRepository = assetRepository;

    private readonly IAssetsExcelExporter _assetsExcelExporter = assetsExcelExporter;

    private readonly ITempFileCacheManager _tempFileCacheManager = tempFileCacheManager;
    private readonly IBinaryObjectManager _binaryObjectManager = binaryObjectManager;

    public virtual async Task<PagedResultDto<GetAssetForViewDto>> GetAll(GetAllAssetsInput input)
    {

        var filteredAssets = _assetRepository.GetAll()
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Category.Contains(input.Filter) || e.Name.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.CategoryFilter), e => e.Category.Contains(input.CategoryFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter));

        var pagedAndFilteredAssets = filteredAssets
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var assets = from o in pagedAndFilteredAssets
                     select new
                     {

                         o.Category,
                         o.Name,
                         o.Document,
                         Id = o.Id
                     };

        var totalCount = await filteredAssets.CountAsync();

        var dbList = await assets.ToListAsync();
        var results = new List<GetAssetForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetAssetForViewDto()
            {
                Asset = new AssetDto
                {

                    Category = o.Category,
                    Name = o.Name,
                    Document = o.Document,
                    Id = o.Id,
                }
            };
            res.Asset.DocumentFileName = await GetBinaryFileName(o.Document);

            results.Add(res);
        }

        return new PagedResultDto<GetAssetForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetAssetForViewDto> GetAssetForView(EntityDto<Guid> input)
    {
        var asset = await _assetRepository.GetAsync(input.Id);

        var output = new GetAssetForViewDto { Asset = ObjectMapper.Map<AssetDto>(asset) };

        output.Asset.DocumentFileName = await GetBinaryFileName(asset.Document);

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_Assets_Edit)]
    public virtual async Task<GetAssetForEditOutput> GetAssetForEdit(EntityDto<Guid> input)
    {
        var asset = await _assetRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetAssetForEditOutput { Asset = ObjectMapper.Map<CreateOrEditAssetDto>(asset) };

        output.DocumentFileName = await GetBinaryFileName(asset.Document);

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditAssetDto input)
    {
        if (input.Id == null)
        {
            await Create(input);
        }
        else
        {
            await Update(input);
        }
    }

    [AbpAuthorize(AppPermissions.Pages_Assets_Create)]
    protected virtual async Task Create(CreateOrEditAssetDto input)
    {
        var asset = ObjectMapper.Map<Asset>(input);

        if (AbpSession.TenantId != null)
        {
            asset.TenantId = (int?)AbpSession.TenantId;
        }

        await _assetRepository.InsertAsync(asset);

        if (!string.IsNullOrEmpty(input.DocumentToken))
        {
            asset.Document = await GetBinaryObjectFromCache(input.DocumentToken);
        }

    }

    [AbpAuthorize(AppPermissions.Pages_Assets_Edit)]
    protected virtual async Task Update(CreateOrEditAssetDto input)
    {
        var asset = await _assetRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, asset);

        if (!string.IsNullOrEmpty(input.DocumentToken))
        {
            asset.Document = await GetBinaryObjectFromCache(input.DocumentToken);
        }

    }

    [AbpAuthorize(AppPermissions.Pages_Assets_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _assetRepository.DeleteAsync(input.Id);
    }

    public virtual async Task<FileDto> GetAssetsToExcel(GetAllAssetsForExcelInput input)
    {

        var filteredAssets = (await _assetRepository.GetAllReadonlyAsync())
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Category.Contains(input.Filter) || e.Name.Contains(input.Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.CategoryFilter), e => e.Category.Contains(input.CategoryFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter));

        var query = (from o in filteredAssets
                     select new GetAssetForViewDto()
                     {
                         Asset = new AssetDto
                         {
                             Category = o.Category,
                             Name = o.Name,
                             Document = o.Document,
                             Id = o.Id
                         }
                     });

        var assetListDtos = await query.ToListAsync();

        return await _assetsExcelExporter.ExportToFile(assetListDtos, input.SelectedColumns);
    }

    protected virtual async Task<Guid?> GetBinaryObjectFromCache(string fileToken)
    {
        if (fileToken.IsNullOrWhiteSpace())
        {
            return null;
        }

        var fileCache = _tempFileCacheManager.GetFileInfo(fileToken);

        if (fileCache == null)
        {
            throw new UserFriendlyException("There is no such file with the token: " + fileToken);
        }

        var storedFile = new BinaryObject(AbpSession.TenantId, fileCache.File, fileCache.FileName);
        await _binaryObjectManager.SaveAsync(storedFile);

        return storedFile.Id;
    }

    protected virtual async Task<string> GetBinaryFileName(Guid? fileId)
    {
        if (!fileId.HasValue)
        {
            return null;
        }

        var file = await _binaryObjectManager.GetOrNullAsync(fileId.Value);
        return file?.Description;
    }

    [AbpAuthorize(AppPermissions.Pages_Assets_Edit)]
    public virtual async Task RemoveDocumentFile(EntityDto<Guid> input)
    {
        var asset = await _assetRepository.FirstOrDefaultAsync(input.Id);
        if (asset == null)
        {
            throw new UserFriendlyException(L("EntityNotFound"));
        }

        if (!asset.Document.HasValue)
        {
            throw new UserFriendlyException(L("FileNotFound"));
        }

        await _binaryObjectManager.DeleteAsync(asset.Document.Value);
        asset.Document = null;
    }

    public async Task<List<string>> GetAssetExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<AssetDto>());
    }

}