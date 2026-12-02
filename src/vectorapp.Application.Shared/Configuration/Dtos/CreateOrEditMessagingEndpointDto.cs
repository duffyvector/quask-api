using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditMessagingEndpointDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(MessagingEndpointConsts.MaxNameLength, MinimumLength = MessagingEndpointConsts.MinNameLength)]
    public string Name { get; set; }

    [Required]
    [StringLength(MessagingEndpointConsts.MaxPhoneNumberLength, MinimumLength = MessagingEndpointConsts.MinPhoneNumberLength)]
    public string PhoneNumber { get; set; }

    [Required]
    [StringLength(MessagingEndpointConsts.MaxAccountSidLength, MinimumLength = MessagingEndpointConsts.MinAccountSidLength)]
    public string AccountSid { get; set; }

    [StringLength(MessagingEndpointConsts.MaxMessagingServiceSidLength, MinimumLength = MessagingEndpointConsts.MinMessagingServiceSidLength)]
    public string MessagingServiceSid { get; set; }

    [Required]
    [StringLength(MessagingEndpointConsts.MaxCredentialReferenceLength, MinimumLength = MessagingEndpointConsts.MinCredentialReferenceLength)]
    public string CredentialReference { get; set; }

    public bool IsActive { get; set; }

}