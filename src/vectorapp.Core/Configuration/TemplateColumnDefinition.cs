using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.Configuration;

[Table("TemplateColumnDefinitions")]
[Audited]
public class TemplateColumnDefinition : Entity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(TemplateColumnDefinitionConsts.MaxSourceColumnNameLength, MinimumLength = TemplateColumnDefinitionConsts.MinSourceColumnNameLength)]
    public virtual string SourceColumnName { get; set; }

    [Required]
    [StringLength(TemplateColumnDefinitionConsts.MaxTargetColumnNameLength, MinimumLength = TemplateColumnDefinitionConsts.MinTargetColumnNameLength)]
    public virtual string TargetColumnName { get; set; }

    [Required]
    [StringLength(TemplateColumnDefinitionConsts.MaxDataTypeLength, MinimumLength = TemplateColumnDefinitionConsts.MinDataTypeLength)]
    public virtual string DataType { get; set; }

    public virtual bool IsNullable { get; set; }

    public virtual bool IsKey { get; set; }

    public virtual int ColumnOrder { get; set; }

    public virtual string ValidationRule { get; set; }

    /// <summary>
    /// Optional default value for the column when creating or altering the table.
    /// Examples: 'GETDATE()', '0', '''N/A''', etc.
    /// </summary>
    public virtual string DefaultValue { get; set; }

    public virtual Guid? ImportTemplateId { get; set; }

    [ForeignKey("ImportTemplateId")]
    public ImportTemplate ImportTemplateFk { get; set; }

}