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

[AbpAuthorize(AppPermissions.Pages_EmailTemplates)]
public class EmailTemplatesAppService(

                IRepository<EmailTemplate, Guid> emailTemplateRepository

                )
             : vectorappAppServiceBase, IEmailTemplatesAppService
{

    private readonly IRepository<EmailTemplate, Guid> _emailTemplateRepository = emailTemplateRepository;

    public virtual async Task<PagedResultDto<GetEmailTemplateForViewDto>> GetAll(GetAllEmailTemplatesInput input)
    {

        var filteredEmailTemplates = _emailTemplateRepository.GetAll()
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Name.Contains(input.Filter) || e.Json.Contains(input.Filter) || e.Html.Contains(input.Filter) || e.Subject.Contains(input.Filter) || e.Attachments.Contains(input.Filter) || e.Cc.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.JsonFilter), e => e.Json.Contains(input.JsonFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.HtmlFilter), e => e.Html.Contains(input.HtmlFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.SubjectFilter), e => e.Subject.Contains(input.SubjectFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.AttachmentsFilter), e => e.Attachments.Contains(input.AttachmentsFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.CcFilter), e => e.Cc.Contains(input.CcFilter));

        var pagedAndFilteredEmailTemplates = filteredEmailTemplates
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var emailTemplates = from o in pagedAndFilteredEmailTemplates
                             select new
                             {

                                 o.Name,
                                 o.Json,
                                 o.Html,
                                 o.Subject,
                                 o.Attachments,
                                 o.Cc,
                                 Id = o.Id
                             };

        var totalCount = await filteredEmailTemplates.CountAsync();

        var dbList = await emailTemplates.ToListAsync();
        var results = new List<GetEmailTemplateForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetEmailTemplateForViewDto()
            {
                EmailTemplate = new EmailTemplateDto
                {

                    Name = o.Name,
                    Json = o.Json,
                    Html = o.Html,
                    Subject = o.Subject,
                    Attachments = o.Attachments,
                    Cc = o.Cc,
                    Id = o.Id,
                }
            };

            results.Add(res);
        }

        return new PagedResultDto<GetEmailTemplateForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetEmailTemplateForViewDto> GetEmailTemplateForView(EntityDto<Guid> input)
    {
        var emailTemplate = await _emailTemplateRepository.GetAsync(input.Id);

        var output = new GetEmailTemplateForViewDto { EmailTemplate = ObjectMapper.Map<EmailTemplateDto>(emailTemplate) };

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_EmailTemplates_Edit)]
    public virtual async Task<GetEmailTemplateForEditOutput> GetEmailTemplateForEdit(EntityDto<Guid> input)
    {
        var emailTemplate = await _emailTemplateRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetEmailTemplateForEditOutput { EmailTemplate = ObjectMapper.Map<CreateOrEditEmailTemplateDto>(emailTemplate) };

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditEmailTemplateDto input)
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

    [AbpAuthorize(AppPermissions.Pages_EmailTemplates_Create)]
    protected virtual async Task Create(CreateOrEditEmailTemplateDto input)
    {
        var emailTemplate = ObjectMapper.Map<EmailTemplate>(input);

        if (AbpSession.TenantId != null)
        {
            emailTemplate.TenantId = (int?)AbpSession.TenantId;
        }

        await _emailTemplateRepository.InsertAsync(emailTemplate);

    }

    [AbpAuthorize(AppPermissions.Pages_EmailTemplates_Edit)]
    protected virtual async Task Update(CreateOrEditEmailTemplateDto input)
    {
        var emailTemplate = await _emailTemplateRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, emailTemplate);

    }

    [AbpAuthorize(AppPermissions.Pages_EmailTemplates_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _emailTemplateRepository.DeleteAsync(input.Id);
    }

}