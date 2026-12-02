using Abp.AutoMapper;
using System;
using System.ComponentModel.DataAnnotations;
using vectorapp.Configuration.Dtos;
using vectorapp.DataImporting.Excel;

namespace vectorapp.Configuration.Importing.Dto;

[AutoMapTo(typeof(ImportTemplate))]
public class ImportImportTemplateDto : ImportFromExcelDto
{
    public string Name { get; set; }
    public string Description { get; set; }
    public string FileType { get; set; }
    public string TargetTableName { get; set; }
    public string ImportStrategy { get; set; }
    public bool Active { get; set; }
    public string FileLink { get; set; }
    public bool FileMapped { get; set; }


}