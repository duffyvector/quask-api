using vectorapp.Configuration;

using System;
using Abp.AutoMapper;
using vectorapp.DataImporting.Excel;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Importing.Dto;

[AutoMapTo(typeof(Prompt))]
public class ImportPromptDto : ImportFromExcelDto
{
    public string UserPrompt { get; set; }
    public string Command { get; set; }
    public string ResultSet { get; set; }
    public string DatasetName { get; set; }

    public Guid? DatasetId { get; set; }
}