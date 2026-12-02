using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("ExportJobExecutions")]
public class ExportJobExecution : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(ExportJobExecutionConsts.MaxStatusLength, MinimumLength = ExportJobExecutionConsts.MinStatusLength)]
    public virtual string Status { get; set; }

    public virtual DateTime ExecutedAt { get; set; }

    public virtual DateTime CompletedAt { get; set; }

    public virtual long DurationMillisectonds { get; set; }

    public virtual long RowsProcessed { get; set; }

    public virtual long RowsExported { get; set; }

    public virtual string ErrorMessage { get; set; }

    public virtual string LogDetails { get; set; }

    public virtual Guid? ExportJobId { get; set; }

    [ForeignKey("ExportJobId")]
    public ExportJob ExportJobFk { get; set; }

}