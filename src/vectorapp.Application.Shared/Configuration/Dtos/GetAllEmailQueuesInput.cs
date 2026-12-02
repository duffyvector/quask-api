using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllEmailQueuesInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string SubjectFilter { get; set; }

    public string EmailToFilter { get; set; }

    public string EmailFromFilter { get; set; }

    public string EmailCCFilter { get; set; }

    public string EmailBCCFilter { get; set; }

    public string StatusFilter { get; set; }

    public string EmailTemplateNameFilter { get; set; }

    public string ExportJobNameFilter { get; set; }

    public string DatasetNameFilter { get; set; }

    public string ConnectionNameFilter { get; set; }

}