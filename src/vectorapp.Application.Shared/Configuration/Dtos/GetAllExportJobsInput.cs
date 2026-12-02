using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllExportJobsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string NameFilter { get; set; }

    public string QueryFilter { get; set; }

    public string JobGroupFilter { get; set; }

    public string ScheduleFilter { get; set; }

    public string ConnectionNameFilter { get; set; }

    public string ConnectionName2Filter { get; set; }

}