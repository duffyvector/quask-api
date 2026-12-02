using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllDashboardsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string TitleFilter { get; set; }

}