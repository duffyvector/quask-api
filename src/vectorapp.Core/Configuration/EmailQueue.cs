using vectorapp.Configuration;
using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("EmailQueues")]
public class EmailQueue : CreationAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [StringLength(EmailQueueConsts.MaxSubjectLength, MinimumLength = EmailQueueConsts.MinSubjectLength)]
    public virtual string Subject { get; set; }

    public virtual string Content { get; set; }

    [StringLength(EmailQueueConsts.MaxEmailToLength, MinimumLength = EmailQueueConsts.MinEmailToLength)]
    public virtual string EmailTo { get; set; }

    [StringLength(EmailQueueConsts.MaxEmailFromLength, MinimumLength = EmailQueueConsts.MinEmailFromLength)]
    public virtual string EmailFrom { get; set; }

    [StringLength(EmailQueueConsts.MaxEmailCCLength, MinimumLength = EmailQueueConsts.MinEmailCCLength)]
    public virtual string EmailCC { get; set; }

    public virtual string EmailBCC { get; set; }

    public virtual string Attachments { get; set; }

    [Required]
    [StringLength(EmailQueueConsts.MaxStatusLength, MinimumLength = EmailQueueConsts.MinStatusLength)]
    public virtual string Status { get; set; }

    public virtual DateTime? SentDtm { get; set; }

    public virtual string ErrorMessage { get; set; }

    /// <summary>
    /// Number of send attempts made
    /// </summary>
    public virtual int RetryCount { get; set; } = 0;

    /// <summary>
    /// Maximum retry attempts before marking as failed
    /// Default: 5
    /// </summary>
    public virtual int MaxRetries { get; set; } = 5;

    /// <summary>
    /// When to attempt the next retry (null if no retry scheduled)
    /// </summary>
    public virtual DateTime? NextRetryTime { get; set; }

    public virtual Guid? EmailTemplateId { get; set; }

    [ForeignKey("EmailTemplateId")]
    public EmailTemplate EmailTemplateFk { get; set; }

    public virtual Guid? ExportJobId { get; set; }

    [ForeignKey("ExportJobId")]
    public ExportJob ExportJobFk { get; set; }

    public virtual Guid? DatasetId { get; set; }

    [ForeignKey("DatasetId")]
    public Dataset DatasetFk { get; set; }

    public virtual Guid? ConnectionId { get; set; }

    [ForeignKey("ConnectionId")]
    public Connection ConnectionFk { get; set; }

}