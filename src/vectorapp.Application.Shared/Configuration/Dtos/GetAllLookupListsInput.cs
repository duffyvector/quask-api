using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllLookupListsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string CodeFilter { get; set; }

    public string NameFilter { get; set; }

    public int? AllowUserAdditionsFilter { get; set; }

    public string LookupValuesFilter { get; set; }

}