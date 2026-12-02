using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditImportColumnMappingDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(ImportColumnMappingConsts.MaxSourceColumnNameLength, MinimumLength = ImportColumnMappingConsts.MinSourceColumnNameLength)]
    public string SourceColumnName { get; set; }

    [Required]
    [StringLength(ImportColumnMappingConsts.MaxTargetColumnNameLength, MinimumLength = ImportColumnMappingConsts.MinTargetColumnNameLength)]
    public string TargetColumnName { get; set; }

    [Required]
    [StringLength(ImportColumnMappingConsts.MaxDataTypeLength, MinimumLength = ImportColumnMappingConsts.MinDataTypeLength)]
    public string DataType { get; set; }

    public long RowsProcessed { get; set; }

    public long ValidationErrors { get; set; }

    public Guid? ImportJobId { get; set; }

    public Guid? TemplateColumnDefinitionId { get; set; }

}