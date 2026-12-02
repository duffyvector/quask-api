using vectorapp.Authorization.Users;

using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.Exporting;
using vectorapp.crm.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Abp.UI;
using vectorapp.Storage;
using System.Globalization;
using System.Data;
using Abp.EntityFrameworkCore;
using Dapper;
using vectorapp.crm;
using vectorapp.CRM.Exporting;
using vectorapp.EntityFrameworkCore;

namespace vectorapp.crm;

[AbpAuthorize(AppPermissions.Pages_Contacts)]
public class ContactsAppService(

                IRepository<Contact, Guid> contactRepository

                    , IDbContextProvider<vectorappDbContext> dbContextProvider

                    , IContactsExcelExporter contactsExcelExporter

                        , IRepository<User, long> lookupUserRepository

                        , RecentItemsAppService recentItemsAppService

                )
             : vectorappAppServiceBase, IContactsAppService
{

    private readonly IRepository<Contact, Guid> _contactRepository = contactRepository;

    private readonly IDbContextProvider<vectorappDbContext> _dbContextProvider = dbContextProvider;

    private readonly IContactsExcelExporter _contactsExcelExporter = contactsExcelExporter;

    private readonly IRepository<User, long> _lookupUserRepository = lookupUserRepository;

    private readonly RecentItemsAppService _recentItemsAppService = recentItemsAppService;

    public virtual async Task<PagedResultDto<GetContactForViewDto>> GetAll(GetAllContactsInput input)
    {

        var filteredContacts = _contactRepository.GetAll()
                        .Include(e => e.ProvisionUserFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.FirstName.Contains(input.Filter) || e.LastName.Contains(input.Filter) || e.Address1.Contains(input.Filter) || e.Address2.Contains(input.Filter) || e.Country.Contains(input.Filter) || e.City.Contains(input.Filter) || e.State.Contains(input.Filter) || e.PostalCode.Contains(input.Filter) || e.Source.Contains(input.Filter) || e.ExternalId.Contains(input.Filter) || e.CompanyName.Contains(input.Filter) || e.FullName.Contains(input.Filter) || e.SortName.Contains(input.Filter) || e.CustomerType.Contains(input.Filter) || e.TimeZoneId.Contains(input.Filter) || e.DataSourceSystem.Contains(input.Filter) || e.SecondaryFirstName.Contains(input.Filter) || e.SecondaryLastName.Contains(input.Filter) || e.FlaggedDetails.Contains(input.Filter) || e.FlaggedNotes.Contains(input.Filter) || e.HomeValue.Contains(input.Filter) || e.HouseholdIncome.Contains(input.Filter) || e.AccountingId.Contains(input.Filter) || e.UtmCampaign.Contains(input.Filter) || e.UtmSource.Contains(input.Filter) || e.UtmMedium.Contains(input.Filter) || e.WebId.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.FirstNameFilter), e => e.FirstName.Contains(input.FirstNameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.LastNameFilter), e => e.LastName.Contains(input.LastNameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.Address1Filter), e => e.Address1.Contains(input.Address1Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.Address2Filter), e => e.Address2.Contains(input.Address2Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.CountryFilter), e => e.Country.Contains(input.CountryFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.CityFilter), e => e.City.Contains(input.CityFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.StateFilter), e => e.State.Contains(input.StateFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.PostalCodeFilter), e => e.PostalCode.Contains(input.PostalCodeFilter))
                        .WhereIf(input.IsProvisionalFilter.HasValue && input.IsProvisionalFilter > -1, e => (input.IsProvisionalFilter == 1 && e.IsProvisional) || (input.IsProvisionalFilter == 0 && !e.IsProvisional))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.SourceFilter), e => e.Source.Contains(input.SourceFilter))
                        .WhereIf(input.MinProvisionDateFilter != null, e => e.ProvisionDate >= input.MinProvisionDateFilter)
                        .WhereIf(input.MaxProvisionDateFilter != null, e => e.ProvisionDate <= input.MaxProvisionDateFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.UserNameFilter), e => e.ProvisionUserFk != null && e.ProvisionUserFk.Name == input.UserNameFilter);

        var pagedAndFilteredContacts = filteredContacts
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var contacts = from o in pagedAndFilteredContacts
                       join o1 in _lookupUserRepository.GetAll() on o.ProvisionUserId equals o1.Id into j1
                       from s1 in j1.DefaultIfEmpty()

                       select new
                       {

                           o.FirstName,
                           o.LastName,
                           o.Address1,
                           o.Address2,
                           o.Country,
                           o.City,
                           o.Latitude,
                           o.Longitude,
                           o.State,
                           o.PostalCode,
                           o.IsProvisional,
                           o.Source,
                           o.ProvisionDate,
                           o.ProvisionUserId,
                           o.DefaultOwnerId,
                           o.LastContactDtm,
                           o.FirstOpportunityDtm,
                           o.FirstApptSetDtm,
                           o.FirstContractDtm,
                           o.ExternalId,
                           o.Commercial,
                           o.CompanyName,
                           o.CustomerType,
                           o.FullName,
                           o.SortName,
                           o.DoNotSellPersonalInfo,
                           o.DoNotCall,
                           o.DoNotText,
                           o.DoNotMail,
                           o.DoNotEmail,
                           o.DoNotSellToCustomer,
                           o.Flagged,
                           o.FlaggedDetails,
                           o.FlaggedNotes,
                           o.YearHomeBuilt,
                           o.HomeValue,
                           o.HouseholdIncome,
                           o.YearHomePurchased,
                           o.AccountingId,
                           o.UtmCampaign,
                           o.UtmSource,
                           o.UtmMedium,
                           o.WebId,
                           o.SecondaryFirstName,
                           o.SecondaryLastName,
                           o.TimeZoneId,
                           o.DataSourceSystem,
                           Id = o.Id,
                           UserName = s1 == null || s1.Name == null ? "" : s1.Name.ToString()
                       };

        var totalCount = await filteredContacts.CountAsync();

        var dbList = await contacts.ToListAsync();
        var results = new List<GetContactForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetContactForViewDto()
            {
                Contact = new ContactDto
                {

                    FirstName = o.FirstName,
                    LastName = o.LastName,
                    Address1 = o.Address1,
                    Address2 = o.Address2,
                    Country = o.Country,
                    City = o.City,
                    Latitude = o.Latitude,
                    Longitude = o.Longitude,
                    State = o.State,
                    PostalCode = o.PostalCode,
                    IsProvisional = o.IsProvisional,
                    Source = o.Source,
                    ProvisionDate = o.ProvisionDate,
                    ProvisionUserId = o.ProvisionUserId,
                    DefaultOwnerId = o.DefaultOwnerId,
                    LastContactDtm = o.LastContactDtm,
                    FirstOpportunityDtm = o.FirstOpportunityDtm,
                    FirstApptSetDtm = o.FirstApptSetDtm,
                    FirstContractDtm = o.FirstContractDtm,
                    ExternalId = o.ExternalId,
                    Commercial = o.Commercial,
                    CompanyName = o.CompanyName,
                    CustomerType = o.CustomerType,
                    FullName = o.FullName,
                    SortName = o.SortName,
                    DoNotSellPersonalInfo = o.DoNotSellPersonalInfo,
                    DoNotCall = o.DoNotCall,
                    DoNotText = o.DoNotText,
                    DoNotMail = o.DoNotMail,
                    DoNotEmail = o.DoNotEmail,
                    DoNotSellToCustomer = o.DoNotSellToCustomer,
                    Flagged = o.Flagged,
                    FlaggedDetails = o.FlaggedDetails,
                    FlaggedNotes = o.FlaggedNotes,
                    YearHomeBuilt = o.YearHomeBuilt,
                    HomeValue = o.HomeValue,
                    HouseholdIncome = o.HouseholdIncome,
                    YearHomePurchased = o.YearHomePurchased,
                    AccountingId = o.AccountingId,
                    UtmCampaign = o.UtmCampaign,
                    UtmSource = o.UtmSource,
                    UtmMedium = o.UtmMedium,
                    WebId = o.WebId,
                    SecondaryFirstName = o.SecondaryFirstName,
                    SecondaryLastName = o.SecondaryLastName,
                    TimeZoneId = o.TimeZoneId,
                    DataSourceSystem = o.DataSourceSystem,
                    Id = o.Id,
                },
                UserName = o.UserName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetContactForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetContactForViewDto> GetContactForView(EntityDto<Guid> input)
    {
        var contact = await _contactRepository.GetAsync(input.Id);

        var output = new GetContactForViewDto { Contact = ObjectMapper.Map<ContactDto>(contact) };

        if (output.Contact.ProvisionUserId != null)
        {
            var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.Contact.ProvisionUserId);
            output.UserName = _lookupUser?.Name.ToString();
        }

        await _recentItemsAppService.RecordContactRecentItem(output.Contact.Id, ResolveContactRecentLabel(output.Contact));

        return output;
    }

    private static string ResolveContactRecentLabel(ContactDto contact)
    {
        if (!contact.SortName.IsNullOrWhiteSpace())
        {
            return contact.SortName;
        }

        if (!contact.FullName.IsNullOrWhiteSpace())
        {
            return contact.FullName;
        }

        return contact.Id.ToString();
    }

    [AbpAuthorize(AppPermissions.Pages_Contacts_Edit)]
    public virtual async Task<GetContactForEditOutput> GetContactForEdit(EntityDto<Guid> input)
    {
        var contact = await _contactRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetContactForEditOutput { Contact = ObjectMapper.Map<CreateOrEditContactDto>(contact) };

        if (output.Contact.ProvisionUserId != null)
        {
            var _lookupUser = await _lookupUserRepository.FirstOrDefaultAsync((long)output.Contact.ProvisionUserId);
            output.UserName = _lookupUser?.Name.ToString();
        }

        await _recentItemsAppService.RecordContactRecentItem(output.Contact.Id.GetValueOrDefault(), output.Contact.SortName);

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditContactDto input)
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

    [AbpAuthorize(AppPermissions.Pages_Contacts_Create)]
    protected virtual async Task Create(CreateOrEditContactDto input)
    {
        var contact = ObjectMapper.Map<Contact>(input);

        if (AbpSession.TenantId != null)
        {
            contact.TenantId = (int?)AbpSession.TenantId;
        }

        await _contactRepository.InsertAsync(contact);

    }

    [AbpAuthorize(AppPermissions.Pages_Contacts_Edit)]
    protected virtual async Task Update(CreateOrEditContactDto input)
    {
        var contact = await _contactRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, contact);

    }

    [AbpAuthorize(AppPermissions.Pages_Contacts_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _contactRepository.DeleteAsync(input.Id);
    }

    public virtual async Task<FileDto> GetContactsToExcel(GetAllContactsForExcelInput input)
    {

        var filteredContacts = (await _contactRepository.GetAllReadonlyAsync())
                    .Include(e => e.ProvisionUserFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.FirstName.Contains(input.Filter) || e.LastName.Contains(input.Filter) || e.Address1.Contains(input.Filter) || e.Address2.Contains(input.Filter) || e.Country.Contains(input.Filter) || e.City.Contains(input.Filter) || e.State.Contains(input.Filter) || e.PostalCode.Contains(input.Filter) || e.Source.Contains(input.Filter) || e.ExternalId.Contains(input.Filter) || e.CompanyName.Contains(input.Filter) || e.FullName.Contains(input.Filter) || e.SortName.Contains(input.Filter) || e.CustomerType.Contains(input.Filter) || e.TimeZoneId.Contains(input.Filter) || e.DataSourceSystem.Contains(input.Filter) || e.SecondaryFirstName.Contains(input.Filter) || e.SecondaryLastName.Contains(input.Filter) || e.FlaggedDetails.Contains(input.Filter) || e.FlaggedNotes.Contains(input.Filter) || e.HomeValue.Contains(input.Filter) || e.HouseholdIncome.Contains(input.Filter) || e.AccountingId.Contains(input.Filter) || e.UtmCampaign.Contains(input.Filter) || e.UtmSource.Contains(input.Filter) || e.UtmMedium.Contains(input.Filter) || e.WebId.Contains(input.Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.FirstNameFilter), e => e.FirstName.Contains(input.FirstNameFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.LastNameFilter), e => e.LastName.Contains(input.LastNameFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Address1Filter), e => e.Address1.Contains(input.Address1Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Address2Filter), e => e.Address2.Contains(input.Address2Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.CountryFilter), e => e.Country.Contains(input.CountryFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.CityFilter), e => e.City.Contains(input.CityFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.StateFilter), e => e.State.Contains(input.StateFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.PostalCodeFilter), e => e.PostalCode.Contains(input.PostalCodeFilter))
                    .WhereIf(input.IsProvisionalFilter.HasValue && input.IsProvisionalFilter > -1, e => (input.IsProvisionalFilter == 1 && e.IsProvisional) || (input.IsProvisionalFilter == 0 && !e.IsProvisional))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.SourceFilter), e => e.Source.Contains(input.SourceFilter))
                    .WhereIf(input.MinProvisionDateFilter != null, e => e.ProvisionDate >= input.MinProvisionDateFilter)
                    .WhereIf(input.MaxProvisionDateFilter != null, e => e.ProvisionDate <= input.MaxProvisionDateFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.UserNameFilter), e => e.ProvisionUserFk != null && e.ProvisionUserFk.Name == input.UserNameFilter)
                    .WhereIf(input.ProvisionUserIdFilter.HasValue, e => e.ProvisionUserId == input.ProvisionUserIdFilter);

        var query = (from o in filteredContacts
                     join o1 in _lookupUserRepository.GetAll() on o.ProvisionUserId equals o1.Id into j1
                     from s1 in j1.DefaultIfEmpty()

                     select new GetContactForViewDto()
                     {
                         Contact = new ContactDto
                         {
                             FirstName = o.FirstName,
                             LastName = o.LastName,
                             Address1 = o.Address1,
                             Address2 = o.Address2,
                             Country = o.Country,
                             City = o.City,
                             Latitude = o.Latitude,
                             Longitude = o.Longitude,
                             State = o.State,
                             PostalCode = o.PostalCode,
                             IsProvisional = o.IsProvisional,
                             Source = o.Source,
                             ProvisionDate = o.ProvisionDate,
                             ProvisionUserId = o.ProvisionUserId,
                              DefaultOwnerId = o.DefaultOwnerId,
                              LastContactDtm = o.LastContactDtm,
                              FirstOpportunityDtm = o.FirstOpportunityDtm,
                              FirstApptSetDtm = o.FirstApptSetDtm,
                              FirstContractDtm = o.FirstContractDtm,
                              ExternalId = o.ExternalId,
                              Commercial = o.Commercial,
                              CompanyName = o.CompanyName,
                              CustomerType = o.CustomerType,
                              FullName = o.FullName,
                              SortName = o.SortName,
                              DoNotSellPersonalInfo = o.DoNotSellPersonalInfo,
                              DoNotCall = o.DoNotCall,
                              DoNotText = o.DoNotText,
                              DoNotMail = o.DoNotMail,
                              DoNotEmail = o.DoNotEmail,
                              DoNotSellToCustomer = o.DoNotSellToCustomer,
                              Flagged = o.Flagged,
                              FlaggedDetails = o.FlaggedDetails,
                              FlaggedNotes = o.FlaggedNotes,
                              YearHomeBuilt = o.YearHomeBuilt,
                              HomeValue = o.HomeValue,
                              HouseholdIncome = o.HouseholdIncome,
                              YearHomePurchased = o.YearHomePurchased,
                              AccountingId = o.AccountingId,
                              UtmCampaign = o.UtmCampaign,
                              UtmSource = o.UtmSource,
                              UtmMedium = o.UtmMedium,
                              WebId = o.WebId,
                              SecondaryFirstName = o.SecondaryFirstName,
                              SecondaryLastName = o.SecondaryLastName,
                              TimeZoneId = o.TimeZoneId,
                              DataSourceSystem = o.DataSourceSystem,
                             Id = o.Id
                         },
                         UserName = s1 == null || s1.Name == null ? "" : s1.Name.ToString()
                     });

        var contactListDtos = await query.ToListAsync();

        return await _contactsExcelExporter.ExportToFile(contactListDtos, input.SelectedColumns);
    }

    [AbpAuthorize(AppPermissions.Pages_Contacts)]
    public async Task<PagedResultDto<ContactUserLookupTableDto>> GetAllUserForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupUserRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var userList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<ContactUserLookupTableDto>();
        foreach (var user in userList)
        {
            lookupTableDtoList.Add(new ContactUserLookupTableDto
            {
                Id = user.Id,
                DisplayName = user.Name.ToString()
            });
        }

        return new PagedResultDto<ContactUserLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    public virtual async Task<ContactMetricsDto> GetContactMetrics(EntityDto<Guid> input)
    {
        var dbContext = await _dbContextProvider.GetDbContextAsync();
        var connection = dbContext.Database.GetDbConnection();
        var dbTransaction = dbContext.Database.CurrentTransaction?.GetDbTransaction();
        var wasOpen = connection.State == ConnectionState.Open;

        if (!wasOpen)
        {
            await connection.OpenAsync();
        }

        try
        {
            var metrics = await connection.QuerySingleOrDefaultAsync<ContactMetricsDto>(
                "[dbo].[GetContactMetrics]",
                new
                {
                    Id = input.Id, 
                    TenantId = AbpSession.TenantId
                },
                transaction: dbTransaction,
                commandType: CommandType.StoredProcedure);

            if (metrics == null)
            {
                throw new UserFriendlyException($"Contact with id '{input.Id}' was not found.");
            }

            return metrics;
        }
        finally
        {
            if (!wasOpen)
            {
                await connection.CloseAsync();
            }
        }
    }

    public async Task<List<string>> GetContactExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<ContactDto>());
    }

}