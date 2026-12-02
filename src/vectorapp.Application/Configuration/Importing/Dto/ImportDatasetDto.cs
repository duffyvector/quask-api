using System;
using Abp.AutoMapper;
using vectorapp.DataImporting.Excel;
using vectorapp.Configuration.Dtos;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Importing.Dto;

[AutoMapTo(typeof(Dataset))]
public class ImportDatasetDto : ImportFromExcelDto
{
    public string Name { get; set; }
    public string SystemPrompt { get; set; }
    public string ConnectionString { get; set; }
    public string ConnectionType { get; set; }
    public string AIEndPoint { get; set; }

}