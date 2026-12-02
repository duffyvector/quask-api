using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditImportTemplateDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(ImportTemplateConsts.MaxNameLength, MinimumLength = ImportTemplateConsts.MinNameLength)]
    public string Name { get; set; }

    public string Description { get; set; }

    [Required]
    [StringLength(ImportTemplateConsts.MaxFileTypeLength, MinimumLength = ImportTemplateConsts.MinFileTypeLength)]
    public string FileType { get; set; }

    [Required]
    [StringLength(ImportTemplateConsts.MaxTargetTableNameLength, MinimumLength = ImportTemplateConsts.MinTargetTableNameLength)]
    public string TargetTableName { get; set; }

    [Required]
    [StringLength(ImportTemplateConsts.MaxImportStrategyLength, MinimumLength = ImportTemplateConsts.MinImportStrategyLength)]
    public string ImportStrategy { get; set; }

    [StringLength(ImportTemplateConsts.MaxFileLinkLength, MinimumLength = ImportTemplateConsts.MinFileLinkLength)]
    public string FileLink { get; set; }
    public bool FileMapped { get; set; }
    public bool Active { get; set; }

}