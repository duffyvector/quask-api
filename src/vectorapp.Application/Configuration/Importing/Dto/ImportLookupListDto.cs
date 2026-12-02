using System;
using Abp.AutoMapper;
using vectorapp.DataImporting.Excel;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Importing.Dto;

[AutoMapTo(typeof(LookupList))]
public class ImportLookupListDto : ImportFromExcelDto
{
    public string Code { get; set; }
    public string Name { get; set; }
    public bool AllowUserAdditions { get; set; }
    public string LookupValues { get; set; }

}