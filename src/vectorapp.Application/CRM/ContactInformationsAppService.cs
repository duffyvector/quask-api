using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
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
using vectorapp.crm;

namespace vectorapp.crm;

[AbpAuthorize(AppPermissions.Pages_ContactInformations)]
public class ContactInformationsAppService(

                IRepository<ContactInformation, Guid> contactInformationRepository

                        , IRepository<Contact, Guid> lookupContactRepository

                )
             : vectorappAppServiceBase, IContactInformationsAppService
{

    private readonly IRepository<ContactInformation, Guid> _contactInformationRepository = contactInformationRepository;

    private readonly IRepository<Contact, Guid> _lookupContactRepository = lookupContactRepository;

    public virtual async Task<PagedResultDto<GetContactInformationForViewDto>> GetAll(GetAllContactInformationsInput input)
    {

        var filteredContactInformations = _contactInformationRepository.GetAll()
                        .Include(e => e.ContactFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Type.Contains(input.Filter) || e.Value.Contains(input.Filter) || e.Label.Contains(input.Filter) || e.VerificationStatus.Contains(input.Filter) || e.VerificationSource.Contains(input.Filter) || e.OptedOutNotes.Contains(input.Filter) || e.NormalizedValue.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.TypeFilter), e => e.Type.Contains(input.TypeFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ValueFilter), e => e.Value.Contains(input.ValueFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.LabelFilter), e => e.Label.Contains(input.LabelFilter))
                        .WhereIf(input.IsActiveFilter.HasValue && input.IsActiveFilter > -1, e => (input.IsActiveFilter == 1 && e.IsActive) || (input.IsActiveFilter == 0 && !e.IsActive))
                        .WhereIf(input.IsPrimaryFilter.HasValue && input.IsPrimaryFilter > -1, e => (input.IsPrimaryFilter == 1 && e.IsPrimary) || (input.IsPrimaryFilter == 0 && !e.IsPrimary))
                        .WhereIf(input.MinVerificationDtmFilter != null, e => e.VerificationDtm >= input.MinVerificationDtmFilter)
                        .WhereIf(input.MaxVerificationDtmFilter != null, e => e.VerificationDtm <= input.MaxVerificationDtmFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.VerificationStatusFilter), e => e.VerificationStatus.Contains(input.VerificationStatusFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.VerificationSourceFilter), e => e.VerificationSource.Contains(input.VerificationSourceFilter))
                        .WhereIf(input.OptedOutFilter.HasValue && input.OptedOutFilter > -1, e => (input.OptedOutFilter == 1 && e.OptedOut) || (input.OptedOutFilter == 0 && !e.OptedOut))
                        .WhereIf(input.MinOptedOutDtmFilter != null, e => e.OptedOutDtm >= input.MinOptedOutDtmFilter)
                        .WhereIf(input.MaxOptedOutDtmFilter != null, e => e.OptedOutDtm <= input.MaxOptedOutDtmFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.OptedOutNotesFilter), e => e.OptedOutNotes.Contains(input.OptedOutNotesFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.NormalizedValueFilter), e => e.NormalizedValue.Contains(input.NormalizedValueFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ContactFirstNameFilter), e => e.ContactFk != null && e.ContactFk.FirstName == input.ContactFirstNameFilter);

        var pagedAndFilteredContactInformations = filteredContactInformations
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var contactInformations = from o in pagedAndFilteredContactInformations
                                  join o1 in _lookupContactRepository.GetAll() on o.ContactId equals o1.Id into j1
                                  from s1 in j1.DefaultIfEmpty()

                                  select new
                                  {

                                      o.Type,
                                      o.Value,
                                      o.Label,
                                      o.IsActive,
                                      o.IsPrimary,
                                      o.VerificationDtm,
                                      o.VerificationStatus,
                                      o.VerificationSource,
                                      o.OptedOut,
                                      o.OptedOutDtm,
                                      o.OptedOutNotes,
                                      o.NormalizedValue,
                                      Id = o.Id,
                                      ContactFirstName = s1 == null || s1.FirstName == null ? "" : s1.FirstName.ToString()
                                  };

        var totalCount = await filteredContactInformations.CountAsync();

        var dbList = await contactInformations.ToListAsync();
        var results = new List<GetContactInformationForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetContactInformationForViewDto()
            {
                ContactInformation = new ContactInformationDto
                {

                    Type = o.Type,
                    Value = o.Value,
                    Label = o.Label,
                    IsActive = o.IsActive,
                    IsPrimary = o.IsPrimary,
                    VerificationDtm = o.VerificationDtm,
                    VerificationStatus = o.VerificationStatus,
                    VerificationSource = o.VerificationSource,
                    OptedOut = o.OptedOut,
                    OptedOutDtm = o.OptedOutDtm,
                    OptedOutNotes = o.OptedOutNotes,
                    NormalizedValue = o.NormalizedValue,
                    Id = o.Id,
                },
                ContactFirstName = o.ContactFirstName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetContactInformationForViewDto>(
            totalCount,
            results
        );

    }

    [AbpAuthorize(AppPermissions.Pages_ContactInformations_Edit)]
    public virtual async Task<GetContactInformationForEditOutput> GetContactInformationForEdit(EntityDto<Guid> input)
    {
        var contactInformation = await _contactInformationRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetContactInformationForEditOutput { ContactInformation = ObjectMapper.Map<CreateOrEditContactInformationDto>(contactInformation) };

        if (output.ContactInformation.ContactId != null)
        {
            var _lookupContact = await _lookupContactRepository.FirstOrDefaultAsync((Guid)output.ContactInformation.ContactId);
            output.ContactFirstName = _lookupContact?.FirstName.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditContactInformationDto input)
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

    [AbpAuthorize(AppPermissions.Pages_ContactInformations_Create)]
    protected virtual async Task Create(CreateOrEditContactInformationDto input)
    {
        var contactInformation = ObjectMapper.Map<ContactInformation>(input);

        if (AbpSession.TenantId != null)
        {
            contactInformation.TenantId = (int?)AbpSession.TenantId;
        }

        await _contactInformationRepository.InsertAsync(contactInformation);

    }

    [AbpAuthorize(AppPermissions.Pages_ContactInformations_Edit)]
    protected virtual async Task Update(CreateOrEditContactInformationDto input)
    {
        var contactInformation = await _contactInformationRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, contactInformation);

    }

    [AbpAuthorize(AppPermissions.Pages_ContactInformations_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _contactInformationRepository.DeleteAsync(input.Id);
    }

    [AbpAuthorize(AppPermissions.Pages_ContactInformations)]
    public async Task<PagedResultDto<ContactInformationContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupContactRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.FirstName != null && e.FirstName.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var contactList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<ContactInformationContactLookupTableDto>();
        foreach (var contact in contactList)
        {
            lookupTableDtoList.Add(new ContactInformationContactLookupTableDto
            {
                Id = contact.Id.ToString(),
                DisplayName = contact.FirstName.ToString()
            });
        }

        return new PagedResultDto<ContactInformationContactLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

}