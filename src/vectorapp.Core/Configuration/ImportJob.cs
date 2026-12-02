using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.Configuration;

[Table("ImportJobs")]
[Audited]
public class ImportJob : CreationAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(ImportJobConsts.MaxFilenameLength, MinimumLength = ImportJobConsts.MinFilenameLength)]
    public virtual string Filename { get; set; }

    [Required]
    [StringLength(ImportJobConsts.MaxFileTypeLength, MinimumLength = ImportJobConsts.MinFileTypeLength)]
    public virtual string FileType { get; set; }

    [Required]
    [StringLength(ImportJobConsts.MaxTargetTableNameLength, MinimumLength = ImportJobConsts.MinTargetTableNameLength)]
    public virtual string TargetTableName { get; set; }

    [Required]
    [StringLength(ImportJobConsts.MaxImpportStrategyLength, MinimumLength = ImportJobConsts.MinImpportStrategyLength)]
    public virtual string ImpportStrategy { get; set; }

    [StringLength(ImportJobConsts.MaxStatusLength, MinimumLength = ImportJobConsts.MinStatusLength)]
    public virtual string Status { get; set; }

    public virtual long TotalRows { get; set; }

    public virtual long InsertedRows { get; set; }

    public virtual long UpdatedRows { get; set; }

    public virtual long FailedRows { get; set; }

    public virtual DateTime StartedDate { get; set; }

    public virtual DateTime CompletedDate { get; set; }

    public virtual string ErrorMessage { get; set; }

    public virtual int VersionNumber { get; set; }

    [StringLength(ImportJobConsts.MaxPeriodLength, MinimumLength = ImportJobConsts.MinPeriodLength)]
    public virtual string Period { get; set; }

    public virtual Guid? ImportTemplateId { get; set; }

    [ForeignKey("ImportTemplateId")]
    public ImportTemplate ImportTemplateFk { get; set; }

}