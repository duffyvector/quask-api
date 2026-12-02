using vectorapp.Configuration;
using vectorapp.Configuration;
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

[AbpAuthorize(AppPermissions.Pages_EmailQueues)]
public class EmailQueuesAppService(

                IRepository<EmailQueue, Guid> emailQueueRepository

                        , IRepository<EmailTemplate, Guid> lookupEmailTemplateRepository

                        , IRepository<ExportJob, Guid> lookupExportJobRepository

                        , IRepository<Dataset, Guid> lookupDatasetRepository

                        , IRepository<Connection, Guid> lookupConnectionRepository

                )
             : vectorappAppServiceBase, IEmailQueuesAppService
{

    private readonly IRepository<EmailQueue, Guid> _emailQueueRepository = emailQueueRepository;

    private readonly IRepository<EmailTemplate, Guid> _lookupEmailTemplateRepository = lookupEmailTemplateRepository;

    private readonly IRepository<ExportJob, Guid> _lookupExportJobRepository = lookupExportJobRepository;

    private readonly IRepository<Dataset, Guid> _lookupDatasetRepository = lookupDatasetRepository;

    private readonly IRepository<Connection, Guid> _lookupConnectionRepository = lookupConnectionRepository;

    public virtual async Task<PagedResultDto<GetEmailQueueForViewDto>> GetAll(GetAllEmailQueuesInput input)
    {

        var filteredEmailQueues = _emailQueueRepository.GetAll()
                        .Include(e => e.EmailTemplateFk)
                        .Include(e => e.ExportJobFk)
                        .Include(e => e.DatasetFk)
                        .Include(e => e.ConnectionFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Subject.Contains(input.Filter) || e.Content.Contains(input.Filter) || e.EmailTo.Contains(input.Filter) || e.EmailFrom.Contains(input.Filter) || e.EmailCC.Contains(input.Filter) || e.EmailBCC.Contains(input.Filter) || e.Attachments.Contains(input.Filter) || e.Status.Contains(input.Filter) || e.ErrorMessage.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.SubjectFilter), e => e.Subject.Contains(input.SubjectFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.EmailToFilter), e => e.EmailTo.Contains(input.EmailToFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.EmailFromFilter), e => e.EmailFrom.Contains(input.EmailFromFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.EmailCCFilter), e => e.EmailCC.Contains(input.EmailCCFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.EmailBCCFilter), e => e.EmailBCC.Contains(input.EmailBCCFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.StatusFilter), e => e.Status.Contains(input.StatusFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.EmailTemplateNameFilter), e => e.EmailTemplateFk != null && e.EmailTemplateFk.Name == input.EmailTemplateNameFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ExportJobNameFilter), e => e.ExportJobFk != null && e.ExportJobFk.Name == input.ExportJobNameFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.DatasetNameFilter), e => e.DatasetFk != null && e.DatasetFk.Name == input.DatasetNameFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ConnectionNameFilter), e => e.ConnectionFk != null && e.ConnectionFk.Name == input.ConnectionNameFilter);

        var pagedAndFilteredEmailQueues = filteredEmailQueues
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var emailQueues = from o in pagedAndFilteredEmailQueues
                          join o1 in _lookupEmailTemplateRepository.GetAll() on o.EmailTemplateId equals o1.Id into j1
                          from s1 in j1.DefaultIfEmpty()

                          join o2 in _lookupExportJobRepository.GetAll() on o.ExportJobId equals o2.Id into j2
                          from s2 in j2.DefaultIfEmpty()

                          join o3 in _lookupDatasetRepository.GetAll() on o.DatasetId equals o3.Id into j3
                          from s3 in j3.DefaultIfEmpty()

                          join o4 in _lookupConnectionRepository.GetAll() on o.ConnectionId equals o4.Id into j4
                          from s4 in j4.DefaultIfEmpty()

                          select new
                          {

                              o.Subject,
                              o.Content,
                              o.EmailTo,
                              o.EmailFrom,
                              o.EmailCC,
                              o.EmailBCC,
                              o.Status,
                              o.SentDtm,
                              Id = o.Id,
                              EmailTemplateName = s1 == null || s1.Name == null ? "" : s1.Name.ToString(),
                              ExportJobName = s2 == null || s2.Name == null ? "" : s2.Name.ToString(),
                              DatasetName = s3 == null || s3.Name == null ? "" : s3.Name.ToString(),
                              ConnectionName = s4 == null || s4.Name == null ? "" : s4.Name.ToString()
                          };

        var totalCount = await filteredEmailQueues.CountAsync();

        var dbList = await emailQueues.ToListAsync();
        var results = new List<GetEmailQueueForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetEmailQueueForViewDto()
            {
                EmailQueue = new EmailQueueDto
                {

                    Subject = o.Subject,
                    Content = o.Content,
                    EmailTo = o.EmailTo,
                    EmailFrom = o.EmailFrom,
                    EmailCC = o.EmailCC,
                    EmailBCC = o.EmailBCC,
                    Status = o.Status,
                    SentDtm = o.SentDtm,
                    Id = o.Id,
                },
                EmailTemplateName = o.EmailTemplateName,
                ExportJobName = o.ExportJobName,
                DatasetName = o.DatasetName,
                ConnectionName = o.ConnectionName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetEmailQueueForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetEmailQueueForViewDto> GetEmailQueueForView(EntityDto<Guid> input)
    {
        var emailQueue = await _emailQueueRepository.GetAsync(input.Id);

        var output = new GetEmailQueueForViewDto { EmailQueue = ObjectMapper.Map<EmailQueueDto>(emailQueue) };

        if (output.EmailQueue.EmailTemplateId != null)
        {
            var _lookupEmailTemplate = await _lookupEmailTemplateRepository.FirstOrDefaultAsync((Guid)output.EmailQueue.EmailTemplateId);
            output.EmailTemplateName = _lookupEmailTemplate?.Name.ToString();
        }

        if (output.EmailQueue.ExportJobId != null)
        {
            var _lookupExportJob = await _lookupExportJobRepository.FirstOrDefaultAsync((Guid)output.EmailQueue.ExportJobId);
            output.ExportJobName = _lookupExportJob?.Name.ToString();
        }

        if (output.EmailQueue.DatasetId != null)
        {
            var _lookupDataset = await _lookupDatasetRepository.FirstOrDefaultAsync((Guid)output.EmailQueue.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        if (output.EmailQueue.ConnectionId != null)
        {
            var _lookupConnection = await _lookupConnectionRepository.FirstOrDefaultAsync((Guid)output.EmailQueue.ConnectionId);
            output.ConnectionName = _lookupConnection?.Name.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_EmailQueues_Edit)]
    public virtual async Task<GetEmailQueueForEditOutput> GetEmailQueueForEdit(EntityDto<Guid> input)
    {
        var emailQueue = await _emailQueueRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetEmailQueueForEditOutput { EmailQueue = ObjectMapper.Map<CreateOrEditEmailQueueDto>(emailQueue) };

        if (output.EmailQueue.EmailTemplateId != null)
        {
            var _lookupEmailTemplate = await _lookupEmailTemplateRepository.FirstOrDefaultAsync((Guid)output.EmailQueue.EmailTemplateId);
            output.EmailTemplateName = _lookupEmailTemplate?.Name.ToString();
        }

        if (output.EmailQueue.ExportJobId != null)
        {
            var _lookupExportJob = await _lookupExportJobRepository.FirstOrDefaultAsync((Guid)output.EmailQueue.ExportJobId);
            output.ExportJobName = _lookupExportJob?.Name.ToString();
        }

        if (output.EmailQueue.DatasetId != null)
        {
            var _lookupDataset = await _lookupDatasetRepository.FirstOrDefaultAsync((Guid)output.EmailQueue.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        if (output.EmailQueue.ConnectionId != null)
        {
            var _lookupConnection = await _lookupConnectionRepository.FirstOrDefaultAsync((Guid)output.EmailQueue.ConnectionId);
            output.ConnectionName = _lookupConnection?.Name.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditEmailQueueDto input)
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

    [AbpAuthorize(AppPermissions.Pages_EmailQueues_Create)]
    protected virtual async Task Create(CreateOrEditEmailQueueDto input)
    {
        var emailQueue = ObjectMapper.Map<EmailQueue>(input);

        if (AbpSession.TenantId != null)
        {
            emailQueue.TenantId = (int?)AbpSession.TenantId;
        }

        await _emailQueueRepository.InsertAsync(emailQueue);

    }

    [AbpAuthorize(AppPermissions.Pages_EmailQueues_Edit)]
    protected virtual async Task Update(CreateOrEditEmailQueueDto input)
    {
        var emailQueue = await _emailQueueRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, emailQueue);

    }

    [AbpAuthorize(AppPermissions.Pages_EmailQueues_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _emailQueueRepository.DeleteAsync(input.Id);
    }

    [AbpAuthorize(AppPermissions.Pages_EmailQueues)]
    public async Task<PagedResultDto<EmailQueueEmailTemplateLookupTableDto>> GetAllEmailTemplateForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupEmailTemplateRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var emailTemplateList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<EmailQueueEmailTemplateLookupTableDto>();
        foreach (var emailTemplate in emailTemplateList)
        {
            lookupTableDtoList.Add(new EmailQueueEmailTemplateLookupTableDto
            {
                Id = emailTemplate.Id.ToString(),
                DisplayName = emailTemplate.Name.ToString()
            });
        }

        return new PagedResultDto<EmailQueueEmailTemplateLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    [AbpAuthorize(AppPermissions.Pages_EmailQueues)]
    public async Task<PagedResultDto<EmailQueueExportJobLookupTableDto>> GetAllExportJobForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupExportJobRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var exportJobList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<EmailQueueExportJobLookupTableDto>();
        foreach (var exportJob in exportJobList)
        {
            lookupTableDtoList.Add(new EmailQueueExportJobLookupTableDto
            {
                Id = exportJob.Id.ToString(),
                DisplayName = exportJob.Name.ToString()
            });
        }

        return new PagedResultDto<EmailQueueExportJobLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    [AbpAuthorize(AppPermissions.Pages_EmailQueues)]
    public async Task<PagedResultDto<EmailQueueDatasetLookupTableDto>> GetAllDatasetForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupDatasetRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var datasetList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<EmailQueueDatasetLookupTableDto>();
        foreach (var dataset in datasetList)
        {
            lookupTableDtoList.Add(new EmailQueueDatasetLookupTableDto
            {
                Id = dataset.Id.ToString(),
                DisplayName = dataset.Name.ToString()
            });
        }

        return new PagedResultDto<EmailQueueDatasetLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    [AbpAuthorize(AppPermissions.Pages_EmailQueues)]
    public async Task<PagedResultDto<EmailQueueConnectionLookupTableDto>> GetAllConnectionForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupConnectionRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var connectionList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<EmailQueueConnectionLookupTableDto>();
        foreach (var connection in connectionList)
        {
            lookupTableDtoList.Add(new EmailQueueConnectionLookupTableDto
            {
                Id = connection.Id.ToString(),
                DisplayName = connection.Name.ToString()
            });
        }

        return new PagedResultDto<EmailQueueConnectionLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

}