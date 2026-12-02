using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("ImportTemplates")]
public class ImportTemplate : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(ImportTemplateConsts.MaxNameLength, MinimumLength = ImportTemplateConsts.MinNameLength)]
    public virtual string Name { get; set; }

    public virtual string Description { get; set; }

    [Required]
    [StringLength(ImportTemplateConsts.MaxFileTypeLength, MinimumLength = ImportTemplateConsts.MinFileTypeLength)]
    public virtual string FileType { get; set; }

    [Required]
    [StringLength(ImportTemplateConsts.MaxTargetTableNameLength, MinimumLength = ImportTemplateConsts.MinTargetTableNameLength)]
    public virtual string TargetTableName { get; set; }

    [Required]
    [StringLength(ImportTemplateConsts.MaxImportStrategyLength, MinimumLength = ImportTemplateConsts.MinImportStrategyLength)]
    public virtual string ImportStrategy { get; set; }

    [StringLength(ImportTemplateConsts.MaxFileLinkLength, MinimumLength = ImportTemplateConsts.MinFileLinkLength)]
    public virtual string FileLink { get; set; }

    public virtual bool FileMapped { get; set; }

    public virtual bool Active { get; set; }

}