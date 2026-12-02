using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllEmailTemplatesInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string NameFilter { get; set; }

    public string JsonFilter { get; set; }

    public string HtmlFilter { get; set; }

    public string SubjectFilter { get; set; }

    public string AttachmentsFilter { get; set; }

    public string CcFilter { get; set; }

}