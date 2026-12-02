using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class TemplateColumnDefinitionDto : EntityDto<Guid>
{
    public string SourceColumnName { get; set; }

    public string TargetColumnName { get; set; }

    public string DataType { get; set; }

    public bool IsNullable { get; set; }

    public bool IsKey { get; set; }

    public int ColumnOrder { get; set; }

    /// <summary>
    /// Optional default value for the column when creating or altering the table.
    /// Examples: 'GETDATE()', '0', '''N/A''', etc.
    /// </summary>
    public string DefaultValue { get; set; }

    public Guid? ImportTemplateId { get; set; }

}