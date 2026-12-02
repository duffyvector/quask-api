using System;
using Abp.AutoMapper;
using vectorapp.DataImporting.Excel;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Importing.Dto;

[AutoMapTo(typeof(Asset))]
public class ImportAssetDto : ImportFromExcelDto
{
    public string Category { get; set; }
    public string Name { get; set; }

}