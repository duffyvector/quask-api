using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.crm;

public interface IContactAttachmentsAppService : IApplicationService 
{
    Task<PagedResultDto<GetContactAttachmentForViewDto>> GetAll(GetAllContactAttachmentsInput input);

        Task<GetContactAttachmentForViewDto> GetContactAttachmentForView(EntityDto<Guid> input);

    Task<GetContactAttachmentForEditOutput> GetContactAttachmentForEdit(EntityDto<Guid> input);
    
    

    Task CreateOrEdit(CreateOrEditContactAttachmentDto input);

    Task<List<ContactAttachmentDto>> CreateManyFromTokens(CreateContactAttachmentsBatchInput input);

    Task Delete(EntityDto<Guid> input);

    

    

    

    

    

    

    

    
    
    
		Task<PagedResultDto<ContactAttachmentContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input);
		
    
    
		Task<ContactAttachmentContactLookupTableDto> CreateContactForLookup(CreateContactForLookupInput input);
		
    
    Task RemoveFileFile(EntityDto<Guid> input);
		
		

    
}
