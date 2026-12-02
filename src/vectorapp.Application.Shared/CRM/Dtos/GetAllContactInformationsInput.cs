using Abp.Application.Services.Dto;
using System;

namespace vectorapp.crm.Dtos;

public class GetAllContactInformationsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string TypeFilter { get; set; }

    public string ValueFilter { get; set; }

    public string LabelFilter { get; set; }

    public int? IsActiveFilter { get; set; }

    public int? IsPrimaryFilter { get; set; }

    public DateTime? MaxVerificationDtmFilter { get; set; }
    public DateTime? MinVerificationDtmFilter { get; set; }

    public string VerificationStatusFilter { get; set; }

    public string VerificationSourceFilter { get; set; }

    public int? OptedOutFilter { get; set; }

    public DateTime? MaxOptedOutDtmFilter { get; set; }
    public DateTime? MinOptedOutDtmFilter { get; set; }

    public string OptedOutNotesFilter { get; set; }

    public string NormalizedValueFilter { get; set; }

    public string ContactFirstNameFilter { get; set; }

}