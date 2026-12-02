using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllMessagingEndpointsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string NameFilter { get; set; }

    public string PhoneNumberFilter { get; set; }

    public string AccountSidFilter { get; set; }

    public string MessagingServiceSidFilter { get; set; }

    public string CredentialReferenceFilter { get; set; }

    public int? IsActiveFilter { get; set; }

}