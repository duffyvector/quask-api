using Abp.Application.Services.Dto;
using System;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class ExportJobDto : EntityDto<Guid>
{
    public string Name { get; set; }

    public string Query { get; set; }

    public string QueryParams { get; set; }

    public string Schedule { get; set; }

    public Guid? ImportConnectionId { get; set; }

    public Guid? ExportConnectionId { get; set; }
    public Guid? ExportDatasetId { get; set; }

    public Guid? FileStorageConnectionId { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public string ContextArray { get; set; }
    public string DateRangeSchedule { get; set; }
    public string ExportFilename { get; set; }

    public string ExportFileFormat { get; set; } = "CSV";

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Email recipients for export report (comma-separated)
    /// Example: "admin@test.com,user@test.com"
    /// </summary>
    public string EmailRecipients { get; set; }

    public Guid? EmailTemplateId { get; set; }
    public string JobGroup { get; set; }
    public string ExportPath { get; set; }
    public DateTime? LastExecutionTime { get; set; }

}