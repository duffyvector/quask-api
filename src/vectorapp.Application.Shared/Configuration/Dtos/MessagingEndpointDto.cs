using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class MessagingEndpointDto : EntityDto<Guid>
{
    public string Name { get; set; }

    public string PhoneNumber { get; set; }

    public string AccountSid { get; set; }

    public string MessagingServiceSid { get; set; }

    public string CredentialReference { get; set; }

    public bool IsActive { get; set; }

}