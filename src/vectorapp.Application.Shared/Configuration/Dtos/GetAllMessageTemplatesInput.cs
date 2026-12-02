using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllMessageTemplatesInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string MessageFilter { get; set; }

    public string CategoryFilter { get; set; }

    public Guid? TemplateRecordTypeIdFilter { get; set; }

    public string NameFilter { get; set; }

    public int? DisabledFilter { get; set; }

}