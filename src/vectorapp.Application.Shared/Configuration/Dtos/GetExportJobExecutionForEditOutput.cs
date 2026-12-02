using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetExportJobExecutionForEditOutput
{
    public CreateOrEditExportJobExecutionDto ExportJobExecution { get; set; }

    public string ExportJobName { get; set; }

}