using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllAssetsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string CategoryFilter { get; set; }

    public string NameFilter { get; set; }

}