using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IAssetReposAppService : IApplicationService 
{
    Task<PagedResultDto<GetAssetRepoForViewDto>> GetAll(GetAllAssetReposInput input);

        Task<GetAssetRepoForViewDto> GetAssetRepoForView(EntityDto<Guid> input);

    Task<GetAssetRepoForEditOutput> GetAssetRepoForEdit(EntityDto<Guid> input);
    
    Task<List<string>> GetAssetRepoExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditAssetRepoDto input);

    Task Delete(EntityDto<Guid> input);

    

    

    

    

    

    

    

    Task<FileDto> GetAssetReposToExcel(GetAllAssetReposForExcelInput input);

		
    
    
    
    
    
    Task RemoveDocumentFile(EntityDto<Guid> input);
		
		

    
}
