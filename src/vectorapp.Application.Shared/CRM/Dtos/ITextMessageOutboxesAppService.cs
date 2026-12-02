using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;
using vectorapp.Dto;
using System.Collections.Generic;
using System.Collections.Generic;

namespace vectorapp.crm.Dtos;

public interface ITextMessageOutboxesAppService : IApplicationService 
{
    Task<PagedResultDto<GetTextMessageOutboxForViewDto>> GetAll(GetAllTextMessageOutboxesInput input);

        Task<GetTextMessageOutboxForViewDto> GetTextMessageOutboxForView(EntityDto<Guid> input);

    Task<GetTextMessageOutboxForEditOutput> GetTextMessageOutboxForEdit(EntityDto<Guid> input);
    
    Task<List<string>> GetTextMessageOutboxExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditTextMessageOutboxDto input);

    Task Delete(EntityDto<Guid> input);

    

    

    

    

    

    

    

    Task<FileDto> GetTextMessageOutboxesToExcel(GetAllTextMessageOutboxesForExcelInput input);

		
    
    
		Task<List<TextMessageOutboxConnectionLookupTableDto>> GetAllConnectionForTableDropdown();
		
    
    
    
    

    
}
