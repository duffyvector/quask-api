using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class EmailQueueDto : EntityDto<Guid>
{
    public string Subject { get; set; }

    public string Content { get; set; }

    public string EmailTo { get; set; }

    public string EmailFrom { get; set; }

    public string EmailCC { get; set; }

    public string EmailBCC { get; set; }

    public string Status { get; set; }

    public DateTime? SentDtm { get; set; }

    public string ErrorMessage { get; set; }

    /// <summary>
    /// Number of send attempts made
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// Maximum retry attempts before marking as failed
    /// </summary>
    public int MaxRetries { get; set; }

    /// <summary>
    /// When to attempt the next retry
    /// </summary>
    public DateTime? NextRetryTime { get; set; }

    public Guid? EmailTemplateId { get; set; }

    public Guid? ExportJobId { get; set; }

    public Guid? DatasetId { get; set; }

    public Guid? ConnectionId { get; set; }

}