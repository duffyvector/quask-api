using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetImportJobForEditOutput
{
    public CreateOrEditImportJobDto ImportJob { get; set; }

    public string ImportTemplateName { get; set; }

}