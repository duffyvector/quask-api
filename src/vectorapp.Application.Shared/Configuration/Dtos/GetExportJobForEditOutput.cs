using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetExportJobForEditOutput
{
    public CreateOrEditExportJobDto ExportJob { get; set; }

    public string ConnectionName { get; set; }

    public string ConnectionName2 { get; set; }
    public string EmailTemplateName { get; set; }

    public string FileStorageConnectionName { get; set; }
}