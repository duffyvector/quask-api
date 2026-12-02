using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetTemplateColumnDefinitionForEditOutput
{
    public CreateOrEditTemplateColumnDefinitionDto TemplateColumnDefinition { get; set; }

    public string ImportTemplateName { get; set; }

}