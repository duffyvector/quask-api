using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllPanelsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string HeaderFilter { get; set; }

    public string FooterFilter { get; set; }

    public string NameFilter { get; set; }

    public Guid? DashboardIdFilter { get; set; }

}