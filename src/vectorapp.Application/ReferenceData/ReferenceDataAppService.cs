using System;
using System.Linq;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using vectorapp.Configuration;
using vectorapp.Configuration.Dtos;
using vectorapp.Product;
using vectorapp.Product.Dtos;
using vectorapp.ReferenceData.Dtos;

namespace vectorapp.ReferenceData;

[AbpAuthorize]
public class ReferenceDataAppService(
    IRepository<ProductCategory, long> productCategoryRepository,
    IRepository<LookupList, Guid> lookupListRepository,
    IRepository<MessageTemplate, Guid> messageTemplateRepository,
    IRepository<HTMLTemplate, Guid> htmlTemplateRepository,
    IRepository<TemplateRecordType, Guid> templateRecordTypeRepository,
    IReferenceDataCacheManager referenceDataCacheManager)
    : vectorappAppServiceBase, IReferenceDataAppService
{
    private readonly IRepository<ProductCategory, long> _productCategoryRepository = productCategoryRepository;
    private readonly IRepository<LookupList, Guid> _lookupListRepository = lookupListRepository;
    private readonly IRepository<MessageTemplate, Guid> _messageTemplateRepository = messageTemplateRepository;
    private readonly IRepository<HTMLTemplate, Guid> _htmlTemplateRepository = htmlTemplateRepository;
    private readonly IRepository<TemplateRecordType, Guid> _templateRecordTypeRepository = templateRecordTypeRepository;
    private readonly IReferenceDataCacheManager _referenceDataCacheManager = referenceDataCacheManager;

    public async Task<ReferenceBootstrapDto> GetBootstrapData()
    {
        var tenantId = AbpSession.TenantId;

        return await _referenceDataCacheManager.GetBootstrapAsync(tenantId, async () =>
        {
            var categories = await _productCategoryRepository.GetAll()
                .OrderBy(x => x.Code)
                .Select(x => new ProductCategoryDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    Code = x.Code,
                    ParentId = x.ParentId
                })
                .ToListAsync();

            var lookupLists = await _lookupListRepository.GetAll()
                .OrderBy(x => x.Code)
                .Select(x => new LookupListDto
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    AllowUserAdditions = x.AllowUserAdditions,
                    MaxValueLength = x.MaxValueLength,
                    LookupValues = x.LookupValues
                })
                .ToListAsync();

            var templateMetadata = await GetTemplateMetadataInternal();

            var version = await _referenceDataCacheManager.GetVersionAsync(tenantId);

            return new ReferenceBootstrapDto
            {
                Version = version,
                GeneratedAtUtc = DateTime.UtcNow,
                ProductCategories = categories,
                LookupLists = lookupLists,
                MessageTemplates = templateMetadata.MessageTemplates,
                HtmlTemplates = templateMetadata.HtmlTemplates
            };
        });
    }

    public async Task<ReferenceTemplateMetadataDto> GetTemplateMetadata()
    {
        var bootstrap = await GetBootstrapData();

        return new ReferenceTemplateMetadataDto
        {
            MessageTemplates = bootstrap.MessageTemplates,
            HtmlTemplates = bootstrap.HtmlTemplates
        };
    }

    public async Task<ReferenceDataVersionDto> GetVersion()
    {
        var version = await _referenceDataCacheManager.GetVersionAsync(AbpSession.TenantId);

        return new ReferenceDataVersionDto
        {
            Version = version,
            GeneratedAtUtc = new DateTime(version, DateTimeKind.Utc)
        };
    }

    private async Task<ReferenceTemplateMetadataDto> GetTemplateMetadataInternal()
    {
        var messageTemplates = await (from messageTemplate in _messageTemplateRepository.GetAll().Where(x => !x.Disabled)
                                      join recordType in _templateRecordTypeRepository.GetAll()
                                          on messageTemplate.TemplateRecordTypeId equals recordType.Id into recordTypeJoin
                                      from recordType in recordTypeJoin.DefaultIfEmpty()
                                      orderby messageTemplate.Name
                                      select new ReferenceMessageTemplateOptionDto
                                      {
                                          Id = messageTemplate.Id,
                                          Name = messageTemplate.Name,
                                          TemplateRecordTypeId = messageTemplate.TemplateRecordTypeId,
                                          TemplateRecordTypeName = recordType == null ? string.Empty : recordType.Name
                                      })
            .ToListAsync();

        var htmlTemplates = await (from htmlTemplate in _htmlTemplateRepository.GetAll().Where(x => x.IsActive)
                                   join recordType in _templateRecordTypeRepository.GetAll()
                                       on htmlTemplate.TemplateRecordTypeId equals recordType.Id into recordTypeJoin
                                   from recordType in recordTypeJoin.DefaultIfEmpty()
                                   orderby htmlTemplate.Name
                                   select new ReferenceHtmlTemplateOptionDto
                                   {
                                       Id = htmlTemplate.Id,
                                       Name = htmlTemplate.Name,
                                       TemplateRecordTypeId = htmlTemplate.TemplateRecordTypeId,
                                       TemplateRecordTypeName = recordType == null ? string.Empty : recordType.Name
                                   })
            .ToListAsync();

        return new ReferenceTemplateMetadataDto
        {
            MessageTemplates = messageTemplates,
            HtmlTemplates = htmlTemplates
        };
    }
}
