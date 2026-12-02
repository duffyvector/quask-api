using vectorapp.Authorization.Users;
using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.crm;

[Table("TextMessages")]
public class TextMessage : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(TextMessageConsts.MaxAuthorTypeLength, MinimumLength = TextMessageConsts.MinAuthorTypeLength)]
    public virtual string AuthorType { get; set; }

    [StringLength(TextMessageConsts.MaxPurposeLength, MinimumLength = TextMessageConsts.MinPurposeLength)]
    public virtual string Purpose { get; set; }

    public virtual Guid ClientRequestId { get; set; }

    [Required]
    [StringLength(TextMessageConsts.MaxDispatchStatusLength, MinimumLength = TextMessageConsts.MinDispatchStatusLength)]
    public virtual string DispatchStatus { get; set; }

    public virtual DateTime ScheduleForDtm { get; set; }

    public virtual DateTime OccurredAtDtm { get; set; }

    public virtual DateTime DeliveredAtDtm { get; set; }

    public virtual string AttachmentsJson { get; set; }

    [StringLength(TextMessageConsts.MaxDispatchErrorLength, MinimumLength = TextMessageConsts.MinDispatchErrorLength)]
    public virtual string DispatchError { get; set; }

    [StringLength(TextMessageConsts.MaxSidLength, MinimumLength = TextMessageConsts.MinSidLength)]
    public virtual string Sid { get; set; }

    [StringLength(TextMessageConsts.MaxAccountSidLength, MinimumLength = TextMessageConsts.MinAccountSidLength)]
    public virtual string AccountSid { get; set; }

    [StringLength(TextMessageConsts.MaxMessagingServiceSidLength, MinimumLength = TextMessageConsts.MinMessagingServiceSidLength)]
    public virtual string MessagingServiceSid { get; set; }

    [Required]
    [StringLength(TextMessageConsts.MaxFromNumberLength, MinimumLength = TextMessageConsts.MinFromNumberLength)]
    public virtual string FromNumber { get; set; }

    [Required]
    [StringLength(TextMessageConsts.MaxToNumberLength, MinimumLength = TextMessageConsts.MinToNumberLength)]
    public virtual string ToNumber { get; set; }

    public virtual string Body { get; set; }

    [Required]
    [StringLength(TextMessageConsts.MaxDirectionLength, MinimumLength = TextMessageConsts.MinDirectionLength)]
    public virtual string Direction { get; set; }

    [StringLength(TextMessageConsts.MaxStatusLength, MinimumLength = TextMessageConsts.MinStatusLength)]
    public virtual string Status { get; set; }

    public virtual int NumSegments { get; set; }

    public virtual int NumMedia { get; set; }

    public virtual DateTime SentDtm { get; set; }

    public virtual int ErrorCode { get; set; }

    [StringLength(TextMessageConsts.MaxErrorMessageLength, MinimumLength = TextMessageConsts.MinErrorMessageLength)]
    public virtual string ErrorMessage { get; set; }

    public virtual decimal Price { get; set; }

    [StringLength(TextMessageConsts.MaxPriceUnitLength, MinimumLength = TextMessageConsts.MinPriceUnitLength)]
    public virtual string PriceUnit { get; set; }

    public virtual Guid? CommunicationThreadId { get; set; }

    [ForeignKey("CommunicationThreadId")]
    public CommunicationThread CommunicationThreadFk { get; set; }

    public virtual long? SenderUserId { get; set; }

    [ForeignKey("SenderUserId")]
    public User SenderUserFk { get; set; }

    public virtual Guid? MessageTemplateId { get; set; }

    [ForeignKey("MessageTemplateId")]
    public MessageTemplate MessageTemplateFk { get; set; }

    public virtual Guid? ContactId { get; set; }

    [ForeignKey("ContactId")]
    public Contact ContactFk { get; set; }

    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public virtual string Media1 { get; set; }
    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public virtual string Media2 { get; set; }
    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public virtual string Media3 { get; set; }
    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public virtual string Media4 { get; set; }
    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public virtual string Media5 { get; set; }
    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public virtual string Media6 { get; set; }
    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public virtual string Media7 { get; set; }
    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public virtual string Media8 { get; set; }
    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public virtual string Media9 { get; set; }
    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public virtual string Media10 { get; set; }

}