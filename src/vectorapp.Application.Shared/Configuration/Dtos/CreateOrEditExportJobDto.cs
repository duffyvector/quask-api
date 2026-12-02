using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditExportJobDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(ExportJobConsts.MaxNameLength, MinimumLength = ExportJobConsts.MinNameLength)]
    public string Name { get; set; }

    public string Query { get; set; }

    public string QueryParams { get; set; }

    [Required]
    [StringLength(ExportJobConsts.MaxScheduleLength, MinimumLength = ExportJobConsts.MinScheduleLength)]
    public string Schedule { get; set; }

    public Guid? ImportConnectionId { get; set; }

    public Guid? ExportConnectionId { get; set; }
    public Guid? ExportDatasetId { get; set; }

    public Guid? FileStorageConnectionId { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    [StringLength(ExportJobConsts.MaxContextArrayLength)]
    public string ContextArray { get; set; }

    [StringLength(100)]
    public virtual string DateRangeSchedule { get; set; }
    [StringLength(255)]
    public virtual string ExportFilename { get; set; }

    /// <summary>
    /// Export file format.
    /// Supported values: "CSV", "Excel", "JSON", "XML", "Parquet"
    /// - CSV: Comma-separated values (default, most compatible)
    /// - Excel: .xlsx format with formatting
    /// - JSON: JSON array format
    /// - XML: XML document format
    /// - Parquet: Columnar storage format (big data friendly)
    /// </summary>
    [StringLength(20)]
    public virtual string ExportFileFormat { get; set; } = "CSV";

    /// <summary>
    /// Whether this export job is currently active/enabled.
    /// Inactive jobs won't execute even if scheduled.
    /// </summary>
    public virtual bool IsActive { get; set; } = true;

    /// <summary>
    /// Email recipients to send export report to.
    /// Comma-separated for multiple recipients.
    /// Example: "admin@company.com,user@company.com"
    /// </summary>
    [StringLength(1000)]
    public virtual string EmailRecipients { get; set; }

    public virtual Guid? EmailTemplateId { get; set; }

    [StringLength(100)]
    public virtual string JobGroup { get; set; }
    [StringLength(500)]
    public virtual string ExportPath { get; set; }
    public virtual DateTime? LastExecutionTime { get; set; }

}