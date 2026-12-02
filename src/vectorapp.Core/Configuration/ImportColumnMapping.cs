using vectorapp.Configuration;
using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("ImportColumnMappings")]
public class ImportColumnMapping : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(ImportColumnMappingConsts.MaxSourceColumnNameLength, MinimumLength = ImportColumnMappingConsts.MinSourceColumnNameLength)]
    public virtual string SourceColumnName { get; set; }

    [Required]
    [StringLength(ImportColumnMappingConsts.MaxTargetColumnNameLength, MinimumLength = ImportColumnMappingConsts.MinTargetColumnNameLength)]
    public virtual string TargetColumnName { get; set; }

    [Required]
    [StringLength(ImportColumnMappingConsts.MaxDataTypeLength, MinimumLength = ImportColumnMappingConsts.MinDataTypeLength)]
    public virtual string DataType { get; set; }

    public virtual long RowsProcessed { get; set; }

    public virtual long ValidationErrors { get; set; }

    public virtual Guid? ImportJobId { get; set; }

    [ForeignKey("ImportJobId")]
    public ImportJob ImportJobFk { get; set; }

    public virtual Guid? TemplateColumnDefinitionId { get; set; }

    [ForeignKey("TemplateColumnDefinitionId")]
    public TemplateColumnDefinition TemplateColumnDefinitionFk { get; set; }

}