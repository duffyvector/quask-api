using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Abp.UI;
using vectorapp.Storage;
using System.Globalization;

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_MessagingEndpoints)]
public class MessagingEndpointsAppService(

                IRepository<MessagingEndpoint, Guid> messagingEndpointRepository

                )
             : vectorappAppServiceBase, IMessagingEndpointsAppService
{

    private readonly IRepository<MessagingEndpoint, Guid> _messagingEndpointRepository = messagingEndpointRepository;

    public virtual async Task<PagedResultDto<GetMessagingEndpointForViewDto>> GetAll(GetAllMessagingEndpointsInput input)
    {

        var filteredMessagingEndpoints = _messagingEndpointRepository.GetAll()
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Name.Contains(input.Filter) || e.PhoneNumber.Contains(input.Filter) || e.AccountSid.Contains(input.Filter) || e.MessagingServiceSid.Contains(input.Filter) || e.CredentialReference.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.PhoneNumberFilter), e => e.PhoneNumber.Contains(input.PhoneNumberFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.AccountSidFilter), e => e.AccountSid.Contains(input.AccountSidFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.MessagingServiceSidFilter), e => e.MessagingServiceSid.Contains(input.MessagingServiceSidFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.CredentialReferenceFilter), e => e.CredentialReference.Contains(input.CredentialReferenceFilter))
                        .WhereIf(input.IsActiveFilter.HasValue && input.IsActiveFilter > -1, e => (input.IsActiveFilter == 1 && e.IsActive) || (input.IsActiveFilter == 0 && !e.IsActive));

        var pagedAndFilteredMessagingEndpoints = filteredMessagingEndpoints
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var messagingEndpoints = from o in pagedAndFilteredMessagingEndpoints
                                 select new
                                 {

                                     o.Name,
                                     o.PhoneNumber,
                                     o.AccountSid,
                                     o.MessagingServiceSid,
                                     o.CredentialReference,
                                     o.IsActive,
                                     Id = o.Id
                                 };

        var totalCount = await filteredMessagingEndpoints.CountAsync();

        var dbList = await messagingEndpoints.ToListAsync();
        var results = new List<GetMessagingEndpointForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetMessagingEndpointForViewDto()
            {
                MessagingEndpoint = new MessagingEndpointDto
                {

                    Name = o.Name,
                    PhoneNumber = o.PhoneNumber,
                    AccountSid = o.AccountSid,
                    MessagingServiceSid = o.MessagingServiceSid,
                    CredentialReference = o.CredentialReference,
                    IsActive = o.IsActive,
                    Id = o.Id,
                }
            };

            results.Add(res);
        }

        return new PagedResultDto<GetMessagingEndpointForViewDto>(
            totalCount,
            results
        );

    }

    [AbpAuthorize(AppPermissions.Pages_MessagingEndpoints_Edit)]
    public virtual async Task<GetMessagingEndpointForEditOutput> GetMessagingEndpointForEdit(EntityDto<Guid> input)
    {
        var messagingEndpoint = await _messagingEndpointRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetMessagingEndpointForEditOutput { MessagingEndpoint = ObjectMapper.Map<CreateOrEditMessagingEndpointDto>(messagingEndpoint) };

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditMessagingEndpointDto input)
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

    [AbpAuthorize(AppPermissions.Pages_MessagingEndpoints_Create)]
    protected virtual async Task Create(CreateOrEditMessagingEndpointDto input)
    {
        var messagingEndpoint = ObjectMapper.Map<MessagingEndpoint>(input);

        if (AbpSession.TenantId != null)
        {
            messagingEndpoint.TenantId = (int?)AbpSession.TenantId;
        }

        await _messagingEndpointRepository.InsertAsync(messagingEndpoint);

    }

    [AbpAuthorize(AppPermissions.Pages_MessagingEndpoints_Edit)]
    protected virtual async Task Update(CreateOrEditMessagingEndpointDto input)
    {
        var messagingEndpoint = await _messagingEndpointRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, messagingEndpoint);

    }

    [AbpAuthorize(AppPermissions.Pages_MessagingEndpoints_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _messagingEndpointRepository.DeleteAsync(input.Id);
    }

}