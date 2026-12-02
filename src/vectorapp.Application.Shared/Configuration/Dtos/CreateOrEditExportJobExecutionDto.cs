using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditExportJobExecutionDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(ExportJobExecutionConsts.MaxStatusLength, MinimumLength = ExportJobExecutionConsts.MinStatusLength)]
    public string Status { get; set; }

    public DateTime ExecutedAt { get; set; }

    public DateTime CompletedAt { get; set; }

    public long DurationMillisectonds { get; set; }

    public long RowsProcessed { get; set; }

    public long RowsExported { get; set; }

    public string ErrorMessage { get; set; }

    public string LogDetails { get; set; }

    public Guid? ExportJobId { get; set; }

}