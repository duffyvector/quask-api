using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetImportColumnMappingForEditOutput
{
    public CreateOrEditImportColumnMappingDto ImportColumnMapping { get; set; }

    public string ImportJobFilename { get; set; }

    public string TemplateColumnDefinitionSourceColumnName { get; set; }

}