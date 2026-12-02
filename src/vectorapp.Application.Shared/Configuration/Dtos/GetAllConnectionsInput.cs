using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllConnectionsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string NameFilter { get; set; }

    public string ConfigurationFilter { get; set; }

    public string ConnectionTypeFilter { get; set; }

}