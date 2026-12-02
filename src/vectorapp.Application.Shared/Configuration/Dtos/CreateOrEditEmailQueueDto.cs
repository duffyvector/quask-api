using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditEmailQueueDto : EntityDto<Guid?>
{

    [StringLength(EmailQueueConsts.MaxSubjectLength, MinimumLength = EmailQueueConsts.MinSubjectLength)]
    public string Subject { get; set; }

    public string Content { get; set; }

    [StringLength(EmailQueueConsts.MaxEmailToLength, MinimumLength = EmailQueueConsts.MinEmailToLength)]
    public string EmailTo { get; set; }

    [StringLength(EmailQueueConsts.MaxEmailFromLength, MinimumLength = EmailQueueConsts.MinEmailFromLength)]
    public string EmailFrom { get; set; }

    [StringLength(EmailQueueConsts.MaxEmailCCLength, MinimumLength = EmailQueueConsts.MinEmailCCLength)]
    public string EmailCC { get; set; }

    public string EmailBCC { get; set; }

    public string Attachments { get; set; }

    [Required]
    [StringLength(EmailQueueConsts.MaxStatusLength, MinimumLength = EmailQueueConsts.MinStatusLength)]
    public string Status { get; set; }

    public DateTime? SentDtm { get; set; }

    public string ErrorMessage { get; set; }

    /// <summary>
    /// Number of send attempts made
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// Maximum retry attempts before marking as failed
    /// </summary>
    public int MaxRetries { get; set; } = 5;

    /// <summary>
    /// When to attempt the next retry
    /// </summary>
    public DateTime? NextRetryTime { get; set; }

    public Guid? EmailTemplateId { get; set; }

    public Guid? ExportJobId { get; set; }

    public Guid? DatasetId { get; set; }

    public Guid? ConnectionId { get; set; }

}