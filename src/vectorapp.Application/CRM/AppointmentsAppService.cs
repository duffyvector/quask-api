using vectorapp.Authorization.Users;

using vectorapp.crm;


using System;
using System.Linq;
using System.Text.Json;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.crm.Exporting;
using vectorapp.Exporting;
using vectorapp.crm.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Abp.UI;
using vectorapp.Storage;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;

namespace vectorapp.crm;

[AbpAuthorize(AppPermissions.Pages_Administration_Appointments)]
public class AppointmentsAppService(
					
                IRepository<Appointment, Guid> appointmentRepository
            
					, IAppointmentsExcelExporter appointmentsExcelExporter
					
						, IRepository<User,long> lookupUserRepository
					
						, IRepository<Contact,Guid> lookupContactRepository
					
						, IRepository<Opportunity,Guid> lookupOpportunityRepository
                        , RecentItemsAppService recentItemsAppService



                )
             : vectorappAppServiceBase, IAppointmentsAppService
{
     
				private readonly IRepository<Appointment, Guid> _appointmentRepository = appointmentRepository;
				
				private readonly IAppointmentsExcelExporter _appointmentsExcelExporter = appointmentsExcelExporter;
			
				
						private readonly IRepository<User,long> _lookupUserRepository = lookupUserRepository;
					
						private readonly IRepository<Contact,Guid> _lookupContactRepository = lookupContactRepository;
					
						private readonly IRepository<Opportunity,Guid> _lookupOpportunityRepository = lookupOpportunityRepository;

    private readonly RecentItemsAppService _recentItemsAppService = recentItemsAppService;



    public virtual async Task<PagedResultDto<GetAppointmentForViewDto>> GetAll(GetAllAppointmentsInput input)
     {
        var filteredAppointments = ApplyFilters(_appointmentRepository.GetAll()
						.Include( e => e.SetterFk)
						.Include( e => e.AssingedToUser1Fk)
						.Include( e => e.AssingedToUser2Fk)
						.Include( e => e.ContactFk)
						.Include( e => e.OpportunityFk), input);

        var appointments = from o in filteredAppointments
                         join o1 in _lookupUserRepository.GetAll() on o.SetterId equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()
                         
                         join o2 in _lookupUserRepository.GetAll() on o.AssingedToUser1Id equals o2.Id into j2
                         from s2 in j2.DefaultIfEmpty()
                         
                         join o3 in _lookupUserRepository.GetAll() on o.AssingedToUser2Id equals o3.Id into j3
                         from s3 in j3.DefaultIfEmpty()
                         
                         join o4 in _lookupContactRepository.GetAll() on o.ContactId equals o4.Id into j4
                         from s4 in j4.DefaultIfEmpty()
                         
                         join o5 in _lookupOpportunityRepository.GetAll() on o.OpportunityId equals o5.Id into j5
                         from s5 in j5.DefaultIfEmpty()
                         
            select new
            {
              
                                o.Comments,
                                o.Type,
                                o.SubType,
                                o.Result,
                                o.SetDtm,
                                o.FirstContractDtm,
                                o.FirstQuoteDtm,
                                o.LostDtm,
                                o.CancelDtm,
                                o.CancelReason,
                                o.ResultDtm,
                                o.ConfirmedDtm,
                                o.ExternalId,
                                o.Address1,
                                o.Address2,
                                o.City,
                                o.Latitude,
                                o.Longitude,
                                o.State,
                                o.PostalCode,
                                o.DataSourceSystem,
                                o.CustomerSortName,
                                o.CustomerFullName,
                                o.County,
                                o.Country,
                                o.YearHomeBuilt,
                                o.Name,
                                o.ApppointmentDate,
                                o.AppointmentTime,
                                o.Duration,
                                o.ComputedStartDtm,
                                o.ComputedEndDtm,
                                o.ConfirmationComments,
                                o.ConfirmedWith,
                                o.Commission1,
                                o.Commission2,
                                o.EmailCustomer,
                                o.EmailUser1,
                                o.EmailUser2,
                                o.TextCustomer,
                                o.EmailCustomerSentDtm,
                                o.EmailSentUser1Dtm,
                                o.EmailSentUser2Dtm,
                                o.TextSentCustomerDtm,
                                o.Flagged,
                                o.FlaggedReason,
                                o.FlaggedDueDtm,
                                o.ResultType,
                                o.ResultSubType,
              Id = o.Id,
                         	UserSurname = s1 == null || s1.Surname == null ? "" : s1.Surname.ToString(),
                         	UserSurname1 = s2 == null || s2.Surname == null ? "" : s2.Surname.ToString(),
                         	UserName2 = s3 == null || s3.Name == null ? "" : s3.Name.ToString(),
                         	ContactLastName = s4 == null || s4.LastName == null ? "" : s4.LastName.ToString(),
                         	OpportunityName = s5 == null || s5.Name == null ? "" : s5.Name.ToString()
            };

        var pagedAndFilteredAppointments = appointments
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredAppointments.CountAsync();

        var dbList = await pagedAndFilteredAppointments.ToListAsync();
        var results = new List<GetAppointmentForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetAppointmentForViewDto()
            {
                Appointment = new AppointmentDto
                {
                   
                                Comments = o.Comments,
                                Type = o.Type,
                                SubType = o.SubType,
                                Result = o.Result,
                                SetDtm = o.SetDtm,
                                FirstContractDtm = o.FirstContractDtm,
                                FirstQuoteDtm = o.FirstQuoteDtm,
                                LostDtm = o.LostDtm,
                                CancelDtm = o.CancelDtm,
                                CancelReason = o.CancelReason,
                                ResultDtm = o.ResultDtm,
                                ConfirmedDtm = o.ConfirmedDtm,
                                ExternalId = o.ExternalId,
                                Address1 = o.Address1,
                                Address2 = o.Address2,
                                City = o.City,
                                Latitude = o.Latitude,
                                Longitude = o.Longitude,
                                State = o.State,
                                PostalCode = o.PostalCode,
                                DataSourceSystem = o.DataSourceSystem,
                                CustomerSortName = o.CustomerSortName,
                                CustomerFullName = o.CustomerFullName,
                                County = o.County,
                                Country = o.Country,
                                YearHomeBuilt = o.YearHomeBuilt,
                                Name = o.Name,
                                ApppointmentDate = o.ApppointmentDate,
                                AppointmentTime = o.AppointmentTime,
                                Duration = o.Duration,
                                ComputedStartDtm = o.ComputedStartDtm,
                                ComputedEndDtm = o.ComputedEndDtm,
                                ConfirmationComments = o.ConfirmationComments,
                                ConfirmedWith = o.ConfirmedWith,
                                Commission1 = o.Commission1,
                                Commission2 = o.Commission2,
                                EmailCustomer = o.EmailCustomer,
                                EmailUser1 = o.EmailUser1,
                                EmailUser2 = o.EmailUser2,
                                TextCustomer = o.TextCustomer,
                                EmailCustomerSentDtm = o.EmailCustomerSentDtm,
                                EmailSentUser1Dtm = o.EmailSentUser1Dtm,
                                EmailSentUser2Dtm = o.EmailSentUser2Dtm,
                                TextSentCustomerDtm = o.TextSentCustomerDtm,
                                Flagged = o.Flagged,
                                FlaggedReason = o.FlaggedReason,
                                FlaggedDueDtm = o.FlaggedDueDtm,
                                ResultType = o.ResultType,
                                ResultSubType = o.ResultSubType,
                    Id = o.Id,
                },
                         	UserSurname = o.UserSurname,
                         	UserSurname1 = o.UserSurname1,
                         	UserName2 = o.UserName2,
                         	ContactLastName = o.ContactLastName,
                         	OpportunityName = o.OpportunityName
            };
            
            
            results.Add(res);
        }

        return new PagedResultDto<GetAppointmentForViewDto>(
            totalCount,
            results
        );
        
     }
		 
		 public virtual async Task<GetAppointmentForViewDto> GetAppointmentForView(EntityDto<Guid> input)
         {
            var appointment = await _appointmentRepository.GetAsync(input.Id);

            var output = new GetAppointmentForViewDto { Appointment = ObjectMapper.Map<AppointmentDto>(appointment) };
			
							if (output.Appointment.SetterId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.Appointment.SetterId);
								output.UserSurname = _lookupUser?.Surname.ToString();
							}
						
							if (output.Appointment.AssingedToUser1Id != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.Appointment.AssingedToUser1Id);
								output.UserSurname1 = _lookupUser?.Surname.ToString();
							}
						
							if (output.Appointment.AssingedToUser2Id != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.Appointment.AssingedToUser2Id);
								output.UserName2 = _lookupUser?.Name.ToString();
							}
						
							if (output.Appointment.ContactId != null)
							{
								var _lookupContact = await _lookupContactRepository.FirstOrDefaultAsync((Guid)output.Appointment.ContactId);
								output.ContactLastName = _lookupContact?.LastName.ToString();
							}
						
							if (output.Appointment.OpportunityId != null)
							{
								var _lookupOpportunity = await _lookupOpportunityRepository.FirstOrDefaultAsync((Guid)output.Appointment.OpportunityId);
								output.OpportunityName = _lookupOpportunity?.Name.ToString();
							}

        await _recentItemsAppService.RecordAppointmentRecentItem(
            output.Appointment.Id,
            output.Appointment.Name,
            output.Appointment.ContactId);


        return output;
         }
     
     [AbpAuthorize(AppPermissions.Pages_Administration_Appointments_Edit)]
     public virtual async Task<GetAppointmentForEditOutput> GetAppointmentForEdit(EntityDto<Guid> input)
     {
        var appointment = await _appointmentRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetAppointmentForEditOutput {Appointment = ObjectMapper.Map<CreateOrEditAppointmentDto>(appointment)};
        
        
							if (output.Appointment.SetterId != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.Appointment.SetterId);
								output.UserSurname = _lookupUser?.Surname.ToString();
							}
						
							if (output.Appointment.AssingedToUser1Id != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.Appointment.AssingedToUser1Id);
								output.UserSurname1 = _lookupUser?.Surname.ToString();
							}
						
							if (output.Appointment.AssingedToUser2Id != null)
							{
								var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.Appointment.AssingedToUser2Id);
								output.UserName2 = _lookupUser?.Name.ToString();
							}
						
							if (output.Appointment.ContactId != null)
							{
								var _lookupContact = await _lookupContactRepository.FirstOrDefaultAsync((Guid)output.Appointment.ContactId);
								output.ContactLastName = _lookupContact?.LastName.ToString();
							}
						
							if (output.Appointment.OpportunityId != null)
							{
								var _lookupOpportunity = await _lookupOpportunityRepository.FirstOrDefaultAsync((Guid)output.Appointment.OpportunityId);
								output.OpportunityName = _lookupOpportunity?.Name.ToString();
							}


        await _recentItemsAppService.RecordOpportunityRecentItem(
    output.Appointment.Id.GetValueOrDefault(),
    output.Appointment.Name,
    output.Appointment.ContactId);


        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditAppointmentDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_Appointments_Create)]
     protected virtual async Task Create(CreateOrEditAppointmentDto input)
     {
        var appointment = ObjectMapper.Map<Appointment>(input);

        
			if (AbpSession.TenantId != null)
			{
				appointment.TenantId = (int?) AbpSession.TenantId;
			}

        UpdateContactOppStatus(appointment);

        await _appointmentRepository.InsertAsync(appointment);
        
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_Appointments_Edit)]
     protected virtual async Task Update(CreateOrEditAppointmentDto input)
     {
        var appointment = await _appointmentRepository.FirstOrDefaultAsync((Guid)input.Id);
         ObjectMapper.Map(input, appointment);
        UpdateContactOppStatus(appointment);
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_Appointments_Delete)]
      public virtual async Task Delete(EntityDto<Guid> input)
      {
         await _appointmentRepository.DeleteAsync(input.Id);
      }

      

      

      

      

      

      

       

      
      private IQueryable<Appointment> ApplyFilters(IQueryable<Appointment> query, GetAllAppointmentsInput input)
      {
         var typeFilter = input.TypeFilter.HasValue
                        ? (Type) input.TypeFilter
                        : default;			
					var resultTypeFilter = input.ResultTypeFilter.HasValue
                        ? (ResultType) input.ResultTypeFilter
                        : default;			
					
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.Comments.Contains(input.Filter) || e.SubType.Contains(input.Filter) || e.Result.Contains(input.Filter) || e.CancelReason.Contains(input.Filter) || e.ExternalId.Contains(input.Filter) || e.Address1.Contains(input.Filter) || e.Address2.Contains(input.Filter) || e.City.Contains(input.Filter) || e.State.Contains(input.Filter) || e.PostalCode.Contains(input.Filter) || e.DataSourceSystem.Contains(input.Filter) || e.CustomerSortName.Contains(input.Filter) || e.CustomerFullName.Contains(input.Filter) || e.County.Contains(input.Filter) || e.Country.Contains(input.Filter) || e.Name.Contains(input.Filter) || e.AppointmentTime.Contains(input.Filter) || e.ConfirmationComments.Contains(input.Filter) || e.ConfirmedWith.Contains(input.Filter) || e.FlaggedReason.Contains(input.Filter) || e.ResultSubType.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CommentsFilter),  e => e.Comments.Contains(input.CommentsFilter))
						.WhereIf(input.TypeFilter.HasValue && input.TypeFilter > -1, e => e.Type == typeFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.SubTypeFilter),  e => e.SubType.Contains(input.SubTypeFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ResultFilter),  e => e.Result.Contains(input.ResultFilter))
						.WhereIf(input.MinSetDtmFilter != null, e => e.SetDtm >= input.MinSetDtmFilter)
						.WhereIf(input.MaxSetDtmFilter != null, e => e.SetDtm <= input.MaxSetDtmFilter)
						.WhereIf(input.MinFirstContractDtmFilter != null, e => e.FirstContractDtm >= input.MinFirstContractDtmFilter)
						.WhereIf(input.MaxFirstContractDtmFilter != null, e => e.FirstContractDtm <= input.MaxFirstContractDtmFilter)
						.WhereIf(input.MinFirstQuoteDtmFilter != null, e => e.FirstQuoteDtm >= input.MinFirstQuoteDtmFilter)
						.WhereIf(input.MaxFirstQuoteDtmFilter != null, e => e.FirstQuoteDtm <= input.MaxFirstQuoteDtmFilter)
						.WhereIf(input.MinLostDtmFilter != null, e => e.LostDtm >= input.MinLostDtmFilter)
						.WhereIf(input.MaxLostDtmFilter != null, e => e.LostDtm <= input.MaxLostDtmFilter)
						.WhereIf(input.MinCancelDtmFilter != null, e => e.CancelDtm >= input.MinCancelDtmFilter)
						.WhereIf(input.MaxCancelDtmFilter != null, e => e.CancelDtm <= input.MaxCancelDtmFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.CancelReasonFilter),  e => e.CancelReason.Contains(input.CancelReasonFilter))
						.WhereIf(input.MinResultDtmFilter != null, e => e.ResultDtm >= input.MinResultDtmFilter)
						.WhereIf(input.MaxResultDtmFilter != null, e => e.ResultDtm <= input.MaxResultDtmFilter)
						.WhereIf(input.MinConfirmedDtmFilter != null, e => e.ConfirmedDtm >= input.MinConfirmedDtmFilter)
						.WhereIf(input.MaxConfirmedDtmFilter != null, e => e.ConfirmedDtm <= input.MaxConfirmedDtmFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ExternalIdFilter),  e => e.ExternalId.Contains(input.ExternalIdFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.Address1Filter),  e => e.Address1.Contains(input.Address1Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.Address2Filter),  e => e.Address2.Contains(input.Address2Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CityFilter),  e => e.City.Contains(input.CityFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.StateFilter),  e => e.State.Contains(input.StateFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.PostalCodeFilter),  e => e.PostalCode.Contains(input.PostalCodeFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.DataSourceSystemFilter),  e => e.DataSourceSystem.Contains(input.DataSourceSystemFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CustomerSortNameFilter),  e => e.CustomerSortName.Contains(input.CustomerSortNameFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CustomerFullNameFilter),  e => e.CustomerFullName.Contains(input.CustomerFullNameFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CountyFilter),  e => e.County.Contains(input.CountyFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CountryFilter),  e => e.Country.Contains(input.CountryFilter))
						.WhereIf(input.MinYearHomeBuiltFilter != null, e => e.YearHomeBuilt >= input.MinYearHomeBuiltFilter)
						.WhereIf(input.MaxYearHomeBuiltFilter != null, e => e.YearHomeBuilt <= input.MaxYearHomeBuiltFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter),  e => e.Name.Contains(input.NameFilter))
						.WhereIf(input.MinApppointmentDateFilter != null, e => e.ApppointmentDate >= input.MinApppointmentDateFilter)
						.WhereIf(input.MaxApppointmentDateFilter != null, e => e.ApppointmentDate <= input.MaxApppointmentDateFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.AppointmentTimeFilter),  e => e.AppointmentTime.Contains(input.AppointmentTimeFilter))
						.WhereIf(input.MinDurationFilter != null, e => e.Duration >= input.MinDurationFilter)
						.WhereIf(input.MaxDurationFilter != null, e => e.Duration <= input.MaxDurationFilter)
						.WhereIf(input.MinComputedStartDtmFilter != null, e => e.ComputedStartDtm >= input.MinComputedStartDtmFilter)
						.WhereIf(input.MaxComputedStartDtmFilter != null, e => e.ComputedStartDtm <= input.MaxComputedStartDtmFilter)
						.WhereIf(input.MinComputedEndDtmFilter != null, e => e.ComputedEndDtm >= input.MinComputedEndDtmFilter)
						.WhereIf(input.MaxComputedEndDtmFilter != null, e => e.ComputedEndDtm <= input.MaxComputedEndDtmFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ConfirmationCommentsFilter),  e => e.ConfirmationComments.Contains(input.ConfirmationCommentsFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ConfirmedWithFilter),  e => e.ConfirmedWith.Contains(input.ConfirmedWithFilter))
						.WhereIf(input.MinCommission1Filter != null, e => e.Commission1 >= input.MinCommission1Filter)
						.WhereIf(input.MaxCommission1Filter != null, e => e.Commission1 <= input.MaxCommission1Filter)
						.WhereIf(input.MinCommission2Filter != null, e => e.Commission2 >= input.MinCommission2Filter)
						.WhereIf(input.MaxCommission2Filter != null, e => e.Commission2 <= input.MaxCommission2Filter)
						.WhereIf(input.EmailCustomerFilter.HasValue && input.EmailCustomerFilter > -1,  e => (input.EmailCustomerFilter == 1 && e.EmailCustomer) || (input.EmailCustomerFilter == 0 && !e.EmailCustomer) )
						.WhereIf(input.EmailUser1Filter.HasValue && input.EmailUser1Filter > -1,  e => (input.EmailUser1Filter == 1 && e.EmailUser1) || (input.EmailUser1Filter == 0 && !e.EmailUser1) )
						.WhereIf(input.EmailUser2Filter.HasValue && input.EmailUser2Filter > -1,  e => (input.EmailUser2Filter == 1 && e.EmailUser2) || (input.EmailUser2Filter == 0 && !e.EmailUser2) )
						.WhereIf(input.TextCustomerFilter.HasValue && input.TextCustomerFilter > -1,  e => (input.TextCustomerFilter == 1 && e.TextCustomer) || (input.TextCustomerFilter == 0 && !e.TextCustomer) )
						.WhereIf(input.MinEmailCustomerSentDtmFilter != null, e => e.EmailCustomerSentDtm >= input.MinEmailCustomerSentDtmFilter)
						.WhereIf(input.MaxEmailCustomerSentDtmFilter != null, e => e.EmailCustomerSentDtm <= input.MaxEmailCustomerSentDtmFilter)
						.WhereIf(input.MinEmailSentUser1DtmFilter != null, e => e.EmailSentUser1Dtm >= input.MinEmailSentUser1DtmFilter)
						.WhereIf(input.MaxEmailSentUser1DtmFilter != null, e => e.EmailSentUser1Dtm <= input.MaxEmailSentUser1DtmFilter)
						.WhereIf(input.MinEmailSentUser2DtmFilter != null, e => e.EmailSentUser2Dtm >= input.MinEmailSentUser2DtmFilter)
						.WhereIf(input.MaxEmailSentUser2DtmFilter != null, e => e.EmailSentUser2Dtm <= input.MaxEmailSentUser2DtmFilter)
						.WhereIf(input.MinTextSentCustomerDtmFilter != null, e => e.TextSentCustomerDtm >= input.MinTextSentCustomerDtmFilter)
						.WhereIf(input.MaxTextSentCustomerDtmFilter != null, e => e.TextSentCustomerDtm <= input.MaxTextSentCustomerDtmFilter)
						.WhereIf(input.FlaggedFilter.HasValue && input.FlaggedFilter > -1,  e => (input.FlaggedFilter == 1 && e.Flagged) || (input.FlaggedFilter == 0 && !e.Flagged) )
						.WhereIf(!string.IsNullOrWhiteSpace(input.FlaggedReasonFilter),  e => e.FlaggedReason.Contains(input.FlaggedReasonFilter))
						.WhereIf(input.MinFlaggedDueDtmFilter != null, e => e.FlaggedDueDtm >= input.MinFlaggedDueDtmFilter)
						.WhereIf(input.MaxFlaggedDueDtmFilter != null, e => e.FlaggedDueDtm <= input.MaxFlaggedDueDtmFilter)
						.WhereIf(input.ResultTypeFilter.HasValue && input.ResultTypeFilter > -1, e => e.ResultType == resultTypeFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ResultSubTypeFilter),  e => e.ResultSubType.Contains(input.ResultSubTypeFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserSurnameFilter), e => e.SetterFk != null && e.SetterFk.Surname == input.UserSurnameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserSurname1Filter), e => e.AssingedToUser1Fk != null && e.AssingedToUser1Fk.Surname == input.UserSurname1Filter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserName2Filter), e => e.AssingedToUser2Fk != null && e.AssingedToUser2Fk.Name == input.UserName2Filter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ContactLastNameFilter), e => e.ContactFk != null && e.ContactFk.LastName == input.ContactLastNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.OpportunityNameFilter), e => e.OpportunityFk != null && e.OpportunityFk.Name == input.OpportunityNameFilter);
      }
       

       

      

		public virtual async Task<FileDto> GetAppointmentsToExcel(GetAllAppointmentsForExcelInput input)
         {
			var typeFilter = input.TypeFilter.HasValue
                        ? (Type) input.TypeFilter
                        : default;			
					var resultTypeFilter = input.ResultTypeFilter.HasValue
                        ? (ResultType) input.ResultTypeFilter
                        : default;			
					
			var filteredAppointments = (await _appointmentRepository.GetAllReadonlyAsync())
						.Include( e => e.SetterFk)
						.Include( e => e.AssingedToUser1Fk)
						.Include( e => e.AssingedToUser2Fk)
						.Include( e => e.ContactFk)
						.Include( e => e.OpportunityFk)
						.WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.Comments.Contains(input.Filter) || e.SubType.Contains(input.Filter) || e.Result.Contains(input.Filter) || e.CancelReason.Contains(input.Filter) || e.ExternalId.Contains(input.Filter) || e.Address1.Contains(input.Filter) || e.Address2.Contains(input.Filter) || e.City.Contains(input.Filter) || e.State.Contains(input.Filter) || e.PostalCode.Contains(input.Filter) || e.DataSourceSystem.Contains(input.Filter) || e.CustomerSortName.Contains(input.Filter) || e.CustomerFullName.Contains(input.Filter) || e.County.Contains(input.Filter) || e.Country.Contains(input.Filter) || e.Name.Contains(input.Filter) || e.AppointmentTime.Contains(input.Filter) || e.ConfirmationComments.Contains(input.Filter) || e.ConfirmedWith.Contains(input.Filter) || e.FlaggedReason.Contains(input.Filter) || e.ResultSubType.Contains(input.Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CommentsFilter),  e => e.Comments.Contains(input.CommentsFilter))
						.WhereIf(input.TypeFilter.HasValue && input.TypeFilter > -1, e => e.Type == typeFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.SubTypeFilter),  e => e.SubType.Contains(input.SubTypeFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ResultFilter),  e => e.Result.Contains(input.ResultFilter))
						.WhereIf(input.MinSetDtmFilter != null, e => e.SetDtm >= input.MinSetDtmFilter)
						.WhereIf(input.MaxSetDtmFilter != null, e => e.SetDtm <= input.MaxSetDtmFilter)
						.WhereIf(input.MinFirstContractDtmFilter != null, e => e.FirstContractDtm >= input.MinFirstContractDtmFilter)
						.WhereIf(input.MaxFirstContractDtmFilter != null, e => e.FirstContractDtm <= input.MaxFirstContractDtmFilter)
						.WhereIf(input.MinFirstQuoteDtmFilter != null, e => e.FirstQuoteDtm >= input.MinFirstQuoteDtmFilter)
						.WhereIf(input.MaxFirstQuoteDtmFilter != null, e => e.FirstQuoteDtm <= input.MaxFirstQuoteDtmFilter)
						.WhereIf(input.MinLostDtmFilter != null, e => e.LostDtm >= input.MinLostDtmFilter)
						.WhereIf(input.MaxLostDtmFilter != null, e => e.LostDtm <= input.MaxLostDtmFilter)
						.WhereIf(input.MinCancelDtmFilter != null, e => e.CancelDtm >= input.MinCancelDtmFilter)
						.WhereIf(input.MaxCancelDtmFilter != null, e => e.CancelDtm <= input.MaxCancelDtmFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.CancelReasonFilter),  e => e.CancelReason.Contains(input.CancelReasonFilter))
						.WhereIf(input.MinResultDtmFilter != null, e => e.ResultDtm >= input.MinResultDtmFilter)
						.WhereIf(input.MaxResultDtmFilter != null, e => e.ResultDtm <= input.MaxResultDtmFilter)
						.WhereIf(input.MinConfirmedDtmFilter != null, e => e.ConfirmedDtm >= input.MinConfirmedDtmFilter)
						.WhereIf(input.MaxConfirmedDtmFilter != null, e => e.ConfirmedDtm <= input.MaxConfirmedDtmFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ExternalIdFilter),  e => e.ExternalId.Contains(input.ExternalIdFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.Address1Filter),  e => e.Address1.Contains(input.Address1Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.Address2Filter),  e => e.Address2.Contains(input.Address2Filter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CityFilter),  e => e.City.Contains(input.CityFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.StateFilter),  e => e.State.Contains(input.StateFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.PostalCodeFilter),  e => e.PostalCode.Contains(input.PostalCodeFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.DataSourceSystemFilter),  e => e.DataSourceSystem.Contains(input.DataSourceSystemFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CustomerSortNameFilter),  e => e.CustomerSortName.Contains(input.CustomerSortNameFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CustomerFullNameFilter),  e => e.CustomerFullName.Contains(input.CustomerFullNameFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CountyFilter),  e => e.County.Contains(input.CountyFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.CountryFilter),  e => e.Country.Contains(input.CountryFilter))
						.WhereIf(input.MinYearHomeBuiltFilter != null, e => e.YearHomeBuilt >= input.MinYearHomeBuiltFilter)
						.WhereIf(input.MaxYearHomeBuiltFilter != null, e => e.YearHomeBuilt <= input.MaxYearHomeBuiltFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter),  e => e.Name.Contains(input.NameFilter))
						.WhereIf(input.MinApppointmentDateFilter != null, e => e.ApppointmentDate >= input.MinApppointmentDateFilter)
						.WhereIf(input.MaxApppointmentDateFilter != null, e => e.ApppointmentDate <= input.MaxApppointmentDateFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.AppointmentTimeFilter),  e => e.AppointmentTime.Contains(input.AppointmentTimeFilter))
						.WhereIf(input.MinDurationFilter != null, e => e.Duration >= input.MinDurationFilter)
						.WhereIf(input.MaxDurationFilter != null, e => e.Duration <= input.MaxDurationFilter)
						.WhereIf(input.MinComputedStartDtmFilter != null, e => e.ComputedStartDtm >= input.MinComputedStartDtmFilter)
						.WhereIf(input.MaxComputedStartDtmFilter != null, e => e.ComputedStartDtm <= input.MaxComputedStartDtmFilter)
						.WhereIf(input.MinComputedEndDtmFilter != null, e => e.ComputedEndDtm >= input.MinComputedEndDtmFilter)
						.WhereIf(input.MaxComputedEndDtmFilter != null, e => e.ComputedEndDtm <= input.MaxComputedEndDtmFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ConfirmationCommentsFilter),  e => e.ConfirmationComments.Contains(input.ConfirmationCommentsFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ConfirmedWithFilter),  e => e.ConfirmedWith.Contains(input.ConfirmedWithFilter))
						.WhereIf(input.MinCommission1Filter != null, e => e.Commission1 >= input.MinCommission1Filter)
						.WhereIf(input.MaxCommission1Filter != null, e => e.Commission1 <= input.MaxCommission1Filter)
						.WhereIf(input.MinCommission2Filter != null, e => e.Commission2 >= input.MinCommission2Filter)
						.WhereIf(input.MaxCommission2Filter != null, e => e.Commission2 <= input.MaxCommission2Filter)
						.WhereIf(input.EmailCustomerFilter.HasValue && input.EmailCustomerFilter > -1,  e => (input.EmailCustomerFilter == 1 && e.EmailCustomer) || (input.EmailCustomerFilter == 0 && !e.EmailCustomer) )
						.WhereIf(input.EmailUser1Filter.HasValue && input.EmailUser1Filter > -1,  e => (input.EmailUser1Filter == 1 && e.EmailUser1) || (input.EmailUser1Filter == 0 && !e.EmailUser1) )
						.WhereIf(input.EmailUser2Filter.HasValue && input.EmailUser2Filter > -1,  e => (input.EmailUser2Filter == 1 && e.EmailUser2) || (input.EmailUser2Filter == 0 && !e.EmailUser2) )
						.WhereIf(input.TextCustomerFilter.HasValue && input.TextCustomerFilter > -1,  e => (input.TextCustomerFilter == 1 && e.TextCustomer) || (input.TextCustomerFilter == 0 && !e.TextCustomer) )
						.WhereIf(input.MinEmailCustomerSentDtmFilter != null, e => e.EmailCustomerSentDtm >= input.MinEmailCustomerSentDtmFilter)
						.WhereIf(input.MaxEmailCustomerSentDtmFilter != null, e => e.EmailCustomerSentDtm <= input.MaxEmailCustomerSentDtmFilter)
						.WhereIf(input.MinEmailSentUser1DtmFilter != null, e => e.EmailSentUser1Dtm >= input.MinEmailSentUser1DtmFilter)
						.WhereIf(input.MaxEmailSentUser1DtmFilter != null, e => e.EmailSentUser1Dtm <= input.MaxEmailSentUser1DtmFilter)
						.WhereIf(input.MinEmailSentUser2DtmFilter != null, e => e.EmailSentUser2Dtm >= input.MinEmailSentUser2DtmFilter)
						.WhereIf(input.MaxEmailSentUser2DtmFilter != null, e => e.EmailSentUser2Dtm <= input.MaxEmailSentUser2DtmFilter)
						.WhereIf(input.MinTextSentCustomerDtmFilter != null, e => e.TextSentCustomerDtm >= input.MinTextSentCustomerDtmFilter)
						.WhereIf(input.MaxTextSentCustomerDtmFilter != null, e => e.TextSentCustomerDtm <= input.MaxTextSentCustomerDtmFilter)
						.WhereIf(input.FlaggedFilter.HasValue && input.FlaggedFilter > -1,  e => (input.FlaggedFilter == 1 && e.Flagged) || (input.FlaggedFilter == 0 && !e.Flagged) )
						.WhereIf(!string.IsNullOrWhiteSpace(input.FlaggedReasonFilter),  e => e.FlaggedReason.Contains(input.FlaggedReasonFilter))
						.WhereIf(input.MinFlaggedDueDtmFilter != null, e => e.FlaggedDueDtm >= input.MinFlaggedDueDtmFilter)
						.WhereIf(input.MaxFlaggedDueDtmFilter != null, e => e.FlaggedDueDtm <= input.MaxFlaggedDueDtmFilter)
						.WhereIf(input.ResultTypeFilter.HasValue && input.ResultTypeFilter > -1, e => e.ResultType == resultTypeFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ResultSubTypeFilter),  e => e.ResultSubType.Contains(input.ResultSubTypeFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserSurnameFilter), e => e.SetterFk != null && e.SetterFk.Surname == input.UserSurnameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserSurname1Filter), e => e.AssingedToUser1Fk != null && e.AssingedToUser1Fk.Surname == input.UserSurname1Filter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.UserName2Filter), e => e.AssingedToUser2Fk != null && e.AssingedToUser2Fk.Name == input.UserName2Filter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ContactLastNameFilter), e => e.ContactFk != null && e.ContactFk.LastName == input.ContactLastNameFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.OpportunityNameFilter), e => e.OpportunityFk != null && e.OpportunityFk.Name == input.OpportunityNameFilter)
                        .WhereIf(input.SetterIdFilter.HasValue, e => e.SetterId == input.SetterIdFilter)
                        .WhereIf(input.AssingedToUser1IdFilter.HasValue, e => e.AssingedToUser1Id == input.AssingedToUser1IdFilter)
                        .WhereIf(input.AssingedToUser2IdFilter.HasValue, e => e.AssingedToUser2Id == input.AssingedToUser2IdFilter)
                        .WhereIf(input.ContactIdFilter != default, e => e.ContactId == input.ContactIdFilter)
                        .WhereIf(input.OpportunityIdFilter.HasValue, e => e.OpportunityId == input.OpportunityIdFilter);

			var query = (from o in filteredAppointments
                         join o1 in _lookupUserRepository.GetAll() on o.SetterId equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()
                         
                         join o2 in _lookupUserRepository.GetAll() on o.AssingedToUser1Id equals o2.Id into j2
                         from s2 in j2.DefaultIfEmpty()
                         
                         join o3 in _lookupUserRepository.GetAll() on o.AssingedToUser2Id equals o3.Id into j3
                         from s3 in j3.DefaultIfEmpty()
                         
                         join o4 in _lookupContactRepository.GetAll() on o.ContactId equals o4.Id into j4
                         from s4 in j4.DefaultIfEmpty()
                         
                         join o5 in _lookupOpportunityRepository.GetAll() on o.OpportunityId equals o5.Id into j5
                         from s5 in j5.DefaultIfEmpty()
                         
                         select new GetAppointmentForViewDto() { 
							Appointment = new AppointmentDto
							{
                                Comments = o.Comments,
                                Type = o.Type,
                                SubType = o.SubType,
                                Result = o.Result,
                                SetDtm = o.SetDtm,
                                FirstContractDtm = o.FirstContractDtm,
                                FirstQuoteDtm = o.FirstQuoteDtm,
                                LostDtm = o.LostDtm,
                                CancelDtm = o.CancelDtm,
                                CancelReason = o.CancelReason,
                                ResultDtm = o.ResultDtm,
                                ConfirmedDtm = o.ConfirmedDtm,
                                ExternalId = o.ExternalId,
                                Address1 = o.Address1,
                                Address2 = o.Address2,
                                City = o.City,
                                Latitude = o.Latitude,
                                Longitude = o.Longitude,
                                State = o.State,
                                PostalCode = o.PostalCode,
                                DataSourceSystem = o.DataSourceSystem,
                                CustomerSortName = o.CustomerSortName,
                                CustomerFullName = o.CustomerFullName,
                                County = o.County,
                                Country = o.Country,
                                YearHomeBuilt = o.YearHomeBuilt,
                                Name = o.Name,
                                ApppointmentDate = o.ApppointmentDate,
                                AppointmentTime = o.AppointmentTime,
                                Duration = o.Duration,
                                ComputedStartDtm = o.ComputedStartDtm,
                                ComputedEndDtm = o.ComputedEndDtm,
                                ConfirmationComments = o.ConfirmationComments,
                                ConfirmedWith = o.ConfirmedWith,
                                Commission1 = o.Commission1,
                                Commission2 = o.Commission2,
                                EmailCustomer = o.EmailCustomer,
                                EmailUser1 = o.EmailUser1,
                                EmailUser2 = o.EmailUser2,
                                TextCustomer = o.TextCustomer,
                                EmailCustomerSentDtm = o.EmailCustomerSentDtm,
                                EmailSentUser1Dtm = o.EmailSentUser1Dtm,
                                EmailSentUser2Dtm = o.EmailSentUser2Dtm,
                                TextSentCustomerDtm = o.TextSentCustomerDtm,
                                Flagged = o.Flagged,
                                FlaggedReason = o.FlaggedReason,
                                FlaggedDueDtm = o.FlaggedDueDtm,
                                ResultType = o.ResultType,
                                ResultSubType = o.ResultSubType,
                                SetterId = o.SetterId,
                                AssingedToUser1Id = o.AssingedToUser1Id,
                                AssingedToUser2Id = o.AssingedToUser2Id,
                                ContactId = o.ContactId,
                                OpportunityId = o.OpportunityId,
                                Id = o.Id
							},
                         	UserSurname = s1 == null || s1.Surname == null ? "" : s1.Surname.ToString(),
                         	UserSurname1 = s2 == null || s2.Surname == null ? "" : s2.Surname.ToString(),
                         	UserName2 = s3 == null || s3.Name == null ? "" : s3.Name.ToString(),
                         	ContactLastName = s4 == null || s4.LastName == null ? "" : s4.LastName.ToString(),
                         	OpportunityName = s5 == null || s5.Name == null ? "" : s5.Name.ToString()
						 });

            var appointmentListDtos = await query.ToListAsync();

            return await _appointmentsExcelExporter.ExportToFile(appointmentListDtos, input.SelectedColumns);
         }



      

		[AbpAuthorize(AppPermissions.Pages_Administration_Appointments)]
         public async Task<PagedResultDto<AppointmentUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupUserRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Surname != null && e.Surname.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var userList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<AppointmentUserLookupTableDto>();
			foreach(var user in userList){
				lookupTableDtoList.Add(new AppointmentUserLookupTableDto
				{
					Id = user.Id,
					DisplayName =  user.Surname.ToString()
				});
			}

            return new PagedResultDto<AppointmentUserLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_Appointments)]
         public async Task<PagedResultDto<AppointmentContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupContactRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.LastName != null && e.LastName.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var contactList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<AppointmentContactLookupTableDto>();
			foreach(var contact in contactList){
				lookupTableDtoList.Add(new AppointmentContactLookupTableDto
				{
					Id = contact.Id.ToString(),
					DisplayName =  contact.LastName.ToString()
				});
			}

            return new PagedResultDto<AppointmentContactLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_Appointments)]
         public async Task<PagedResultDto<AppointmentOpportunityLookupTableDto>> GetAllOpportunityForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupOpportunityRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.Name != null && e.Name.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var opportunityList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<AppointmentOpportunityLookupTableDto>();
			foreach(var opportunity in opportunityList){
				lookupTableDtoList.Add(new AppointmentOpportunityLookupTableDto
				{
					Id = opportunity.Id.ToString(),
					DisplayName =  opportunity.Name.ToString()
				});
			}

            return new PagedResultDto<AppointmentOpportunityLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

       private void UpdateContactOppStatus( Appointment appt) { 
            Contact contact = _lookupContactRepository.Get(appt.ContactId);
            if(contact.FirstApptSetDtm == null)
            {
                contact.FirstApptSetDtm = appt.SetDtm;
                _lookupContactRepository.Update(contact);
            } 
            
            Opportunity opp = _lookupOpportunityRepository.Get(appt.OpportunityId.GetValueOrDefault());
            if(opp.FirstAppointmentDtm == null)
            {
                opp.FirstAppointmentDtm = appt.ApppointmentDate;
                _lookupOpportunityRepository.Update(opp);
            }
           

    }

		[AbpAuthorize(AppPermissions.Pages_Administration_Appointments_Create)]
         public async Task<AppointmentContactLookupTableDto> CreateContactForLookup(CreateContactForLookupInput input)
         {
            var contact = ObjectMapper.Map<Contact>(input);

            await _lookupContactRepository.InsertAsync(contact);
            await CurrentUnitOfWork.SaveChangesAsync();

            return new AppointmentContactLookupTableDto
            {
                Id = contact.Id.ToString(),
                DisplayName = contact.LastName.ToString()
            };
         }

		[AbpAuthorize(AppPermissions.Pages_Administration_Appointments_Create)]
         public async Task<AppointmentOpportunityLookupTableDto> CreateOpportunityForLookup(CreateOpportunityForLookupInput input)
         {
            var opportunity = ObjectMapper.Map<Opportunity>(input);

            await _lookupOpportunityRepository.InsertAsync(opportunity);
            await CurrentUnitOfWork.SaveChangesAsync();

            return new AppointmentOpportunityLookupTableDto
            {
                Id = opportunity.Id.ToString(),
                DisplayName = opportunity.Name.ToString()
            };
         }

      

     
     
     
              public async Task<List<string>> GetAppointmentExcelColumnsToExcel()
                    {
                        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<AppointmentDto>());
                    }
            

     
}
