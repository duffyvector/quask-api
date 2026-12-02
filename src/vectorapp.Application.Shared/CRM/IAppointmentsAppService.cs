using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.crm;

public interface IAppointmentsAppService : IApplicationService 
{
    Task<PagedResultDto<GetAppointmentForViewDto>> GetAll(GetAllAppointmentsInput input);

        Task<GetAppointmentForViewDto> GetAppointmentForView(EntityDto<Guid> input);

    Task<GetAppointmentForEditOutput> GetAppointmentForEdit(EntityDto<Guid> input);
    
    Task<List<string>> GetAppointmentExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditAppointmentDto input);

    Task Delete(EntityDto<Guid> input);

    

    

    

    

    

    

    

    Task<FileDto> GetAppointmentsToExcel(GetAllAppointmentsForExcelInput input);

		
    
    
		Task<PagedResultDto<AppointmentUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input);
		
		Task<PagedResultDto<AppointmentContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input);
		
		Task<PagedResultDto<AppointmentOpportunityLookupTableDto>> GetAllOpportunityForLookupTable(GetAllForLookupTableInput input);
		
    
    
		Task<AppointmentContactLookupTableDto> CreateContactForLookup(CreateContactForLookupInput input);
		
		Task<AppointmentOpportunityLookupTableDto> CreateOpportunityForLookup(CreateOpportunityForLookupInput input);
		
    
    

    
}
