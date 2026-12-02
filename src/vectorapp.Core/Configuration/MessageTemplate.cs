using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.Configuration;

[Table("MessageTemplates")]
[Audited]
public class MessageTemplate : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(MessageTemplateConsts.MaxMessageLength, MinimumLength = MessageTemplateConsts.MinMessageLength)]
    public virtual string Message { get; set; }

    [Required]
    [StringLength(MessageTemplateConsts.MaxNameLength, MinimumLength = MessageTemplateConsts.MinNameLength)]
    public virtual string Name { get; set; }

    public virtual Guid? TemplateRecordTypeId { get; set; }
    public TemplateRecordType TemplateRecordTypeFk { get; set; }

    public virtual TextMessagePurpose TextMessagePurpose { get; set; } = TextMessagePurpose.Transactional;

    public virtual bool Disabled { get; set; }

    [StringLength(MessageTemplateConsts.MaxCategoryLength, MinimumLength = MessageTemplateConsts.MinCategoryLength)]
    public string Category { get; set; }


}