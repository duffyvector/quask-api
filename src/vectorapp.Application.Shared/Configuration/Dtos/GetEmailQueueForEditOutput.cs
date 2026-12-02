using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetEmailQueueForEditOutput
{
    public CreateOrEditEmailQueueDto EmailQueue { get; set; }

    public string EmailTemplateName { get; set; }

    public string ExportJobName { get; set; }

    public string DatasetName { get; set; }

    public string ConnectionName { get; set; }

}