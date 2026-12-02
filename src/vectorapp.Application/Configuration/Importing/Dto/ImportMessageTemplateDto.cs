using System;
using Abp.AutoMapper;
using vectorapp.DataImporting.Excel;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Importing.Dto;

[AutoMapTo(typeof(MessageTemplate))]
public class ImportMessageTemplateDto : ImportFromExcelDto
{
    public string Message { get; set; }
    public string Category { get; set; }
    public string Name { get; set; }
    public bool Disabled { get; set; }

}