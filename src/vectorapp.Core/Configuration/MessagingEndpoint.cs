using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.Configuration;

[Table("MessagingEndpoints")]
[Audited]
public class MessagingEndpoint : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(MessagingEndpointConsts.MaxNameLength, MinimumLength = MessagingEndpointConsts.MinNameLength)]
    public virtual string Name { get; set; }

    [Required]
    [StringLength(MessagingEndpointConsts.MaxPhoneNumberLength, MinimumLength = MessagingEndpointConsts.MinPhoneNumberLength)]
    public virtual string PhoneNumber { get; set; }

    [Required]
    [StringLength(MessagingEndpointConsts.MaxAccountSidLength, MinimumLength = MessagingEndpointConsts.MinAccountSidLength)]
    public virtual string AccountSid { get; set; }

    [StringLength(MessagingEndpointConsts.MaxMessagingServiceSidLength, MinimumLength = MessagingEndpointConsts.MinMessagingServiceSidLength)]
    public virtual string MessagingServiceSid { get; set; }

    [Required]
    [StringLength(MessagingEndpointConsts.MaxCredentialReferenceLength, MinimumLength = MessagingEndpointConsts.MinCredentialReferenceLength)]
    public virtual string CredentialReference { get; set; }

    public virtual bool IsActive { get; set; }

}