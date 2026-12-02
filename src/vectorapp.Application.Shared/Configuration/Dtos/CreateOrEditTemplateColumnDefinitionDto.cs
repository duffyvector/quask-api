using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditTemplateColumnDefinitionDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(TemplateColumnDefinitionConsts.MaxSourceColumnNameLength, MinimumLength = TemplateColumnDefinitionConsts.MinSourceColumnNameLength)]
    public string SourceColumnName { get; set; }

    [Required]
    [StringLength(TemplateColumnDefinitionConsts.MaxTargetColumnNameLength, MinimumLength = TemplateColumnDefinitionConsts.MinTargetColumnNameLength)]
    public string TargetColumnName { get; set; }

    [Required]
    [StringLength(TemplateColumnDefinitionConsts.MaxDataTypeLength, MinimumLength = TemplateColumnDefinitionConsts.MinDataTypeLength)]
    public string DataType { get; set; }

    public bool IsNullable { get; set; }

    public bool IsKey { get; set; }

    public int ColumnOrder { get; set; }

    public string ValidationRule { get; set; }

    /// <summary>
    /// Optional default value for the column when creating or altering the table.
    /// Examples: 'GETDATE()', '0', '''N/A''', etc.
    /// </summary>
    public string DefaultValue { get; set; }

    public Guid? ImportTemplateId { get; set; }

}