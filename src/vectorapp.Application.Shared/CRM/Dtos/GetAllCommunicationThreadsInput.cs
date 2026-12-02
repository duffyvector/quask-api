using Abp.Application.Services.Dto;
using System;

namespace vectorapp.crm.Dtos;

public class GetAllCommunicationThreadsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string ContactPhoneNumberFilter { get; set; }

    public DateTime? MaxLastMessageDtmFilter { get; set; }
    public DateTime? MinLastMessageDtmFilter { get; set; }

    public string MessageTemplateNameFilter { get; set; }

    public string ContactFirstNameFilter { get; set; }

    public string ContactInformationDisplayPropertyFilter { get; set; }

}