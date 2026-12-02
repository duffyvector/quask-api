


using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Extensions;
using Abp.Linq.Extensions;
using Abp.UI;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using vectorapp.Authorization;
using vectorapp.Configuration.Dtos;
using vectorapp.Configuration.Exporting;
using vectorapp.Dto;
using vectorapp.Exporting;
using vectorapp.Storage;
using System.Globalization;

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_Administration_AssetRepos)]
public class AssetReposAppService(

				IRepository<AssetRepo, Guid> assetRepoRepository

					, IAssetReposExcelExporter assetReposExcelExporter


				, ITempFileCacheManager tempFileCacheManager
				, IBinaryObjectManager binaryObjectManager
				, IAppConfigurationAccessor appConfigurationAccessor

				)
			 : vectorappAppServiceBase, IAssetReposAppService
{

				private readonly IRepository<AssetRepo, Guid> _assetRepoRepository = assetRepoRepository;


				private readonly IAssetReposExcelExporter _assetReposExcelExporter = assetReposExcelExporter;



					private readonly ITempFileCacheManager _tempFileCacheManager = tempFileCacheManager;
					private readonly IBinaryObjectManager _binaryObjectManager = binaryObjectManager;
					private readonly IConfigurationRoot _appConfiguration = appConfigurationAccessor.Configuration;



     public virtual async Task<PagedResultDto<GetAssetRepoForViewDto>> GetAll(GetAllAssetReposInput input)
     {
        var filteredAssetRepos = ApplyFilters(_assetRepoRepository.GetAll(), input);

        var assetRepos = from o in filteredAssetRepos
            select new
            {
              
                                o.Name,
                                o.ContentType,
                                o.Url,
                                o.Description,
                                o.Category,
              Id = o.Id
            };

        var pagedAndFilteredAssetRepos = assetRepos
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredAssetRepos.CountAsync();

        var dbList = await pagedAndFilteredAssetRepos.ToListAsync();
        var results = new List<GetAssetRepoForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetAssetRepoForViewDto()
            {
                AssetRepo = new AssetRepoDto
                {
                   
                                Name = o.Name,
                                ContentType = o.ContentType,
                                Url = o.Url,
                                Description = o.Description,
                                Category = o.Category,
                    Id = o.Id,
                }
            };
            
            
            results.Add(res);
        }

        return new PagedResultDto<GetAssetRepoForViewDto>(
            totalCount,
            results
        );
        
     }
		 
		 public virtual async Task<GetAssetRepoForViewDto> GetAssetRepoForView(EntityDto<Guid> input)
         {
            var assetRepo = await _assetRepoRepository.GetAsync(input.Id);

            var output = new GetAssetRepoForViewDto { AssetRepo = ObjectMapper.Map<AssetRepoDto>(assetRepo) };
			
			
            return output;
         }
     
     [AbpAuthorize(AppPermissions.Pages_Administration_AssetRepos_Edit)]
     public virtual async Task<GetAssetRepoForEditOutput> GetAssetRepoForEdit(EntityDto<Guid> input)
     {
        var assetRepo = await _assetRepoRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetAssetRepoForEditOutput {AssetRepo = ObjectMapper.Map<CreateOrEditAssetRepoDto>(assetRepo)};
        output.DocumentFileName = await GetBinaryFileName(assetRepo.Document);
        
        
        
        
        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditAssetRepoDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

	 [AbpAuthorize(AppPermissions.Pages_Administration_AssetRepos_Create)]
	 protected virtual async Task Create(CreateOrEditAssetRepoDto input)
	 {
		if (string.IsNullOrWhiteSpace(input.DocumentToken))
		{
			throw new UserFriendlyException("A document file is required.");
		}

		var assetRepo = ObjectMapper.Map<AssetRepo>(input);
		assetRepo.Document = null;
		assetRepo.Url = null;
		assetRepo.ContentType = null;


			if (AbpSession.TenantId != null)
			{
				assetRepo.TenantId = (int?) AbpSession.TenantId;
			}


						var fileCache = _tempFileCacheManager.GetFileInfo(input.DocumentToken);
						if (fileCache == null)
						{
							throw new UserFriendlyException("There is no such file with the token: " + input.DocumentToken);
						}

						assetRepo.Document = await GetBinaryObjectFromCache(input.DocumentToken);
						var (blobUrl, contentType) = await UploadAssetToBlobStorageAsync(fileCache.File, fileCache.FileName);
						assetRepo.Url = blobUrl;
						assetRepo.ContentType = contentType;

		await _assetRepoRepository.InsertAsync(assetRepo);

	 }

	 [AbpAuthorize(AppPermissions.Pages_Administration_AssetRepos_Edit)]
	 protected virtual async Task Update(CreateOrEditAssetRepoDto input)
	 {
		var assetRepo = await _assetRepoRepository.FirstOrDefaultAsync((Guid)input.Id);
		var existingDocument = assetRepo.Document;
		var existingUrl = assetRepo.Url;
		var existingContentType = assetRepo.ContentType;

		 ObjectMapper.Map(input, assetRepo);
		 assetRepo.Document = existingDocument;
		 assetRepo.Url = existingUrl;
		 assetRepo.ContentType = existingContentType;

						if(!string.IsNullOrEmpty(input.DocumentToken))
						{
							var fileCache = _tempFileCacheManager.GetFileInfo(input.DocumentToken);
							if (fileCache == null)
							{
								throw new UserFriendlyException("There is no such file with the token: " + input.DocumentToken);
							}

							var replacementDocument = await GetBinaryObjectFromCache(input.DocumentToken);
							var (blobUrl, contentType) = await UploadAssetToBlobStorageAsync(fileCache.File, fileCache.FileName);
							assetRepo.Document = replacementDocument;
							assetRepo.Url = blobUrl;
							assetRepo.ContentType = contentType;

							if (existingDocument.HasValue)
							{
								await _binaryObjectManager.DeleteAsync(existingDocument.Value);
							}

							await DeleteAssetBlobIfExistsAsync(existingUrl);
						}

	 }

     [AbpAuthorize(AppPermissions.Pages_Administration_AssetRepos_Delete)]
      public virtual async Task Delete(EntityDto<Guid> input)
      {
         await _assetRepoRepository.DeleteAsync(input.Id);
      }

      

      

      

      

      

      

       

      
      private IQueryable<AssetRepo> ApplyFilters(IQueryable<AssetRepo> query, GetAllAssetReposInput input)
      {
         
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.Name.Contains(input.Filter) || e.ContentType.Contains(input.Filter) || e.Url.Contains(input.Filter) || e.Description.Contains(input.Filter) || e.Category.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter),  e => e.Name.Contains(input.NameFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ContentTypeFilter),  e => e.ContentType.Contains(input.ContentTypeFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.UrlFilter),  e => e.Url.Contains(input.UrlFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.DescriptionFilter),  e => e.Description.Contains(input.DescriptionFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CategoryFilter),  e => e.Category.Contains(input.CategoryFilter));
      }
       

       

      

		public virtual async Task<FileDto> GetAssetReposToExcel(GetAllAssetReposForExcelInput input)
         {
			
			var filteredAssetRepos = (await _assetRepoRepository.GetAllReadonlyAsync())
						.WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.Name.Contains(input.Filter) || e.ContentType.Contains(input.Filter) || e.Url.Contains(input.Filter) || e.Description.Contains(input.Filter) || e.Category.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter),  e => e.Name.Contains(input.NameFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ContentTypeFilter),  e => e.ContentType.Contains(input.ContentTypeFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.UrlFilter),  e => e.Url.Contains(input.UrlFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.DescriptionFilter),  e => e.Description.Contains(input.DescriptionFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CategoryFilter),  e => e.Category.Contains(input.CategoryFilter));

			var query = (from o in filteredAssetRepos
                         select new GetAssetRepoForViewDto() { 
							AssetRepo = new AssetRepoDto
							{
                                Name = o.Name,
                                ContentType = o.ContentType,
                                Url = o.Url,
                                Description = o.Description,
                                Category = o.Category,
                                Id = o.Id
							}
						 });

            var assetRepoListDtos = await query.ToListAsync();

            return await _assetReposExcelExporter.ExportToFile(assetRepoListDtos, input.SelectedColumns);
         }



      

      

      
                private static readonly Dictionary<string, string> _mimeTypes = new(StringComparer.OrdinalIgnoreCase)
                {
                    { ".jpg",  "image/jpeg" },
                    { ".jpeg", "image/jpeg" },
                    { ".png",  "image/png" },
                    { ".gif",  "image/gif" },
                    { ".webp", "image/webp" },
                    { ".svg",  "image/svg+xml" },
                    { ".pdf",  "application/pdf" },
                    { ".mp4",  "video/mp4" },
                    { ".mp3",  "audio/mpeg" },
                    { ".txt",  "text/plain" },
                    { ".html", "text/html" },
                    { ".css",  "text/css" },
                    { ".js",   "application/javascript" },
                    { ".json", "application/json" },
                };

                private static string DetectContentType(string fileName)
                {
                    var ext = Path.GetExtension(fileName);
                    return _mimeTypes.TryGetValue(ext, out var ct) ? ct : "application/octet-stream";
                }

                private async Task<(string url, string contentType)> UploadAssetToBlobStorageAsync(byte[] fileBytes, string fileName)
                {
                    var connectionString = _appConfiguration["AzureBlob:ConnectionString"];
                    if (string.IsNullOrWhiteSpace(connectionString))
                        throw new UserFriendlyException("Azure Blob Storage connection string is not configured.");

                    var containerName = _appConfiguration["AzureBlob:AssetsContainer"] ?? "assets";
                    var contentType = DetectContentType(fileName);

                    var tenantId = AbpSession.TenantId;
                    var blobPath = tenantId.HasValue
                        ? $"tenant_{tenantId}/{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}_{fileName}"
                        : $"host/{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}_{fileName}";

                    var blobServiceClient = new BlobServiceClient(connectionString);
                    var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
                    await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);

                    var blobClient = containerClient.GetBlobClient(blobPath);
                    using var ms = new MemoryStream(fileBytes);
                    await blobClient.UploadAsync(ms, new BlobUploadOptions
                    {
                        HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
                    });

                    return (blobClient.Uri.ToString(), contentType);
                }

                private async Task DeleteAssetBlobIfExistsAsync(string blobUrl)
                {
                    if (string.IsNullOrWhiteSpace(blobUrl))
                    {
                        return;
                    }

                    var connectionString = _appConfiguration["AzureBlob:ConnectionString"];
                    var containerName = _appConfiguration["AzureBlob:AssetsContainer"] ?? "assets";
                    if (string.IsNullOrWhiteSpace(connectionString) || !Uri.TryCreate(blobUrl, UriKind.Absolute, out var uri))
                    {
                        return;
                    }

                    var containerSegment = "/" + containerName + "/";
                    var segmentIndex = uri.AbsolutePath.IndexOf(containerSegment, StringComparison.OrdinalIgnoreCase);
                    if (segmentIndex < 0)
                    {
                        return;
                    }

                    var blobName = Uri.UnescapeDataString(uri.AbsolutePath[(segmentIndex + containerSegment.Length)..]);
                    var blobServiceClient = new BlobServiceClient(connectionString);
                    await blobServiceClient
                        .GetBlobContainerClient(containerName)
                        .GetBlobClient(blobName)
                        .DeleteIfExistsAsync();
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
		

     
                    [AbpAuthorize(AppPermissions.Pages_Administration_AssetRepos_Edit)]
                    public virtual async Task RemoveDocumentFile(EntityDto<Guid> input)
                    {
                        await Task.CompletedTask;
                        throw new UserFriendlyException("Asset files cannot be removed. Replace the file instead.");
                    }        
        
     
     
              public async Task<List<string>> GetAssetRepoExcelColumnsToExcel()
                    {
                        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<AssetRepoDto>());
                    }
            

     
}
