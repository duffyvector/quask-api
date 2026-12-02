using vectorapp.Configuration;

using System;
using Abp.AutoMapper;
using vectorapp.DataImporting.Excel;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Importing.Dto;

[AutoMapTo(typeof(ExportJobExecution))]
public class ImportExportJobExecutionDto : ImportFromExcelDto
{
    public string Status { get; set; }
    public DateTime ExecutedAt { get; set; }
    public DateTime CompletedAt { get; set; }
    public long DurationMillisectonds { get; set; }
    public long RowsProcessed { get; set; }
    public long RowsExported { get; set; }
    public string ErrorMessage { get; set; }
    public string LogDetails { get; set; }
    public string ExportJobName { get; set; }

    public Guid? ExportJobId { get; set; }
}