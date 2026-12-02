using vectorapp.Configuration;
using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("ExportJobs")]
public class ExportJob : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(ExportJobConsts.MaxNameLength, MinimumLength = ExportJobConsts.MinNameLength)]
    public virtual string Name { get; set; }

    public virtual string Query { get; set; }

    public virtual string QueryParams { get; set; }

    [Required]
    [StringLength(ExportJobConsts.MaxScheduleLength, MinimumLength = ExportJobConsts.MinScheduleLength)]
    public virtual string Schedule { get; set; }

    public virtual Guid? ImportConnectionId { get; set; }

    [ForeignKey("ImportConnectionId")]
    public Connection ImportConnectionFk { get; set; }

    public virtual Guid? ExportConnectionId { get; set; }

    [ForeignKey("ExportConnectionId")]
    public Connection ExportConnectionFk { get; set; }

    public virtual Guid? ExportDatasetId { get; set; }

    [ForeignKey("ExportDatasetId")]
    public Dataset ExportDatasetFk { get; set; }

    public virtual Guid? FileStorageConnectionId { get; set; }

    /// <summary>
    /// The date range schedule type for calculating StartDate/EndDate dynamically.
    /// Examples: "daily", "weekly", "monthly", "yearly", "ytd", "mtd", "lastmonth", "lastmonthyeartodate",
    /// "rolling30days", "rolling90days", "rollingyear", "last7days", "lastquarter", "biweekly"
    /// If set, StartDate and EndDate are recalculated each job execution based on this schedule.
    /// If StartDate and EndDate are manually set (not null), they take priority over this schedule.
    /// This field drives the LOVs (List of Values) shown in the UI for date range selection.
    /// </summary>
    [StringLength(100)]
    public virtual string DateRangeSchedule { get; set; }

    /// <summary>
    /// Optional start date for query filtering (e.g., for date range queries).
    /// If set, this takes priority over DateRangeSchedule.
    /// Used for manual overrides of the dynamic schedule.
    /// </summary>
    public virtual DateTime? StartDate { get; set; }

    /// <summary>
    /// Optional end date for query filtering (e.g., for date range queries).
    /// If set, this takes priority over DateRangeSchedule.
    /// Used for manual overrides of the dynamic schedule.
    /// </summary>
    public virtual DateTime? EndDate { get; set; }

    /// <summary>
    /// JSON dictionary containing contextual parameters for the report query.
    /// Examples: {"Region": "North America", "Store": "001", "Year": "2024"}
    /// This allows dynamic query parameterization beyond the fixed StartDate and EndDate.
    /// Can be used by both the query execution and the Dataset/DataAgent for context substitution.
    /// </summary>
    [StringLength(ExportJobConsts.MaxContextArrayLength)]
    public virtual string ContextArray { get; set; }

    /// <summary>
    /// Filename (without extension) for exported files.
    /// Supports dynamic tokens for substitution:
    /// - {{Date}} → Current date (YYYYMMDD format)
    /// - {{DateTime}} → Current date/time (YYYYMMDDHHmmss)
    /// - {{JobName}} → The export job name
    /// Example: "Sales_Report_{{Date}}" → "Sales_Report_20240515.csv"
    /// If not set, defaults to job name with timestamp.
    /// </summary>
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
    /// Custom blob storage path/folder structure for exported files.
    /// Supports dynamic tokens for substitution:
    /// - {{Date}} → Current date (YYYY-MM-DD format)
    /// - {{Year}} → Current year (YYYY)
    /// - {{Month}} → Current month (MM)
    /// - {{JobName}} → The export job name
    /// Example: "exports/{{Year}}/{{Month}}/{{JobName}}" → "exports/2025/06/SalesReport"
    /// If not set, defaults to: "exports/{exportJobId}/{YYYY-MM-DD}"
    /// This path is used when uploading to Azure Blob Storage.
    /// </summary>
    [StringLength(500)]
    public virtual string ExportPath { get; set; }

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

    /// <summary>
    /// The last time this export job was executed/scheduled.
    /// Null if the job has never been executed.
    /// Updated each time the job runs (whether successful or failed).
    /// Useful for monitoring, debugging, and UI display to show users when the job last ran.
    /// </summary>
    public virtual DateTime? LastExecutionTime { get; set; }
}