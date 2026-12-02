using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface ITemplateRecordTypesAppService : IApplicationService 
{
    Task<PagedResultDto<GetTemplateRecordTypeForViewDto>> GetAll(GetAllTemplateRecordTypesInput input);

        Task<GetTemplateRecordTypeForViewDto> GetTemplateRecordTypeForView(EntityDto<Guid> input);

    Task<GetTemplateRecordTypeForEditOutput> GetTemplateRecordTypeForEdit(EntityDto<Guid> input);
    
    

    Task CreateOrEdit(CreateOrEditTemplateRecordTypeDto input);

    Task Delete(EntityDto<Guid> input);

    

    

    

    

    

    

    

    
    
    
    
    
    
    

    
}
