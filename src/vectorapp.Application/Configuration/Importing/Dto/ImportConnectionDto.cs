using System;
using Abp.AutoMapper;
using vectorapp.DataImporting.Excel;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Importing.Dto;

[AutoMapTo(typeof(Connection))]
public class ImportConnectionDto : ImportFromExcelDto
{
    public string Name { get; set; }
    public string Configuration { get; set; }
    public string ConnectionType { get; set; }

}