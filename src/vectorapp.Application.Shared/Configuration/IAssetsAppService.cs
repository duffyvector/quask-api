using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IAssetsAppService : IApplicationService
{
    Task<PagedResultDto<GetAssetForViewDto>> GetAll(GetAllAssetsInput input);

    Task<GetAssetForViewDto> GetAssetForView(EntityDto<Guid> input);

    Task<GetAssetForEditOutput> GetAssetForEdit(EntityDto<Guid> input);

    Task<List<string>> GetAssetExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditAssetDto input);

    Task Delete(EntityDto<Guid> input);

    Task<FileDto> GetAssetsToExcel(GetAllAssetsForExcelInput input);

    Task RemoveDocumentFile(EntityDto<Guid> input);

}