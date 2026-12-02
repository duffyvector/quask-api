using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllHTMLTemplatesInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string NameFilter { get; set; }

    public string HTMLFilter { get; set; }

    public string ExportJobNameFilter { get; set; }

}