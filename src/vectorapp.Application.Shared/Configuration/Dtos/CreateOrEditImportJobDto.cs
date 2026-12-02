using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditImportJobDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(ImportJobConsts.MaxFilenameLength, MinimumLength = ImportJobConsts.MinFilenameLength)]
    public string Filename { get; set; }

    [Required]
    [StringLength(ImportJobConsts.MaxFileTypeLength, MinimumLength = ImportJobConsts.MinFileTypeLength)]
    public string FileType { get; set; }

    [Required]
    [StringLength(ImportJobConsts.MaxTargetTableNameLength, MinimumLength = ImportJobConsts.MinTargetTableNameLength)]
    public string TargetTableName { get; set; }

    [Required]
    [StringLength(ImportJobConsts.MaxImpportStrategyLength, MinimumLength = ImportJobConsts.MinImpportStrategyLength)]
    public string ImpportStrategy { get; set; }

    [StringLength(ImportJobConsts.MaxStatusLength, MinimumLength = ImportJobConsts.MinStatusLength)]
    public string Status { get; set; }

    public long TotalRows { get; set; }

    public long InsertedRows { get; set; }

    public long UpdatedRows { get; set; }

    public long FailedRows { get; set; }

    public DateTime StartedDate { get; set; }

    public DateTime CompletedDate { get; set; }

    public string ErrorMessage { get; set; }

    public int VersionNumber { get; set; }

    [StringLength(ImportJobConsts.MaxPeriodLength, MinimumLength = ImportJobConsts.MinPeriodLength)]
    public string Period { get; set; }

    public Guid? ImportTemplateId { get; set; }

}