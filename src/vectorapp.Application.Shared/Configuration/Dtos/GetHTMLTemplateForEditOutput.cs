using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetHTMLTemplateForEditOutput
{
    public CreateOrEditHTMLTemplateDto HTMLTemplate { get; set; }

    public string ExportJobName { get; set; }
    public string TemplateRecordTypeName { get; set; }

}