using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;
using vectorapp.crm;

namespace vectorapp.crm.Dtos;

public class CreateOrEditTextMessageDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(TextMessageConsts.MaxAuthorTypeLength, MinimumLength = TextMessageConsts.MinAuthorTypeLength)]
    public string AuthorType { get; set; }

    [StringLength(TextMessageConsts.MaxPurposeLength, MinimumLength = TextMessageConsts.MinPurposeLength)]
    public string Purpose { get; set; }

    public Guid ClientRequestId { get; set; }

    [Required]
    [StringLength(TextMessageConsts.MaxDispatchStatusLength, MinimumLength = TextMessageConsts.MinDispatchStatusLength)]
    public string DispatchStatus { get; set; }

    public DateTime ScheduleForDtm { get; set; }

    public DateTime OccurredAtDtm { get; set; }

    public DateTime DeliveredAtDtm { get; set; }

    public string AttachmentsJson { get; set; }

    [StringLength(TextMessageConsts.MaxDispatchErrorLength, MinimumLength = TextMessageConsts.MinDispatchErrorLength)]
    public string DispatchError { get; set; }

    [StringLength(TextMessageConsts.MaxSidLength, MinimumLength = TextMessageConsts.MinSidLength)]
    public string Sid { get; set; }

    [StringLength(TextMessageConsts.MaxAccountSidLength, MinimumLength = TextMessageConsts.MinAccountSidLength)]
    public string AccountSid { get; set; }

    [StringLength(TextMessageConsts.MaxMessagingServiceSidLength, MinimumLength = TextMessageConsts.MinMessagingServiceSidLength)]
    public string MessagingServiceSid { get; set; }

    [Required]
    [StringLength(TextMessageConsts.MaxFromNumberLength, MinimumLength = TextMessageConsts.MinFromNumberLength)]
    public string FromNumber { get; set; }

    [Required]
    [StringLength(TextMessageConsts.MaxToNumberLength, MinimumLength = TextMessageConsts.MinToNumberLength)]
    public string ToNumber { get; set; }

    public string Body { get; set; }

    [Required]
    [StringLength(TextMessageConsts.MaxDirectionLength, MinimumLength = TextMessageConsts.MinDirectionLength)]
    public string Direction { get; set; }

    [StringLength(TextMessageConsts.MaxStatusLength, MinimumLength = TextMessageConsts.MinStatusLength)]
    public string Status { get; set; }

    public int NumSegments { get; set; }

    public int NumMedia { get; set; }

    public DateTime SentDtm { get; set; }

    public int ErrorCode { get; set; }

    [StringLength(TextMessageConsts.MaxErrorMessageLength, MinimumLength = TextMessageConsts.MinErrorMessageLength)]
    public string ErrorMessage { get; set; }

    public decimal Price { get; set; }

    [StringLength(TextMessageConsts.MaxPriceUnitLength, MinimumLength = TextMessageConsts.MinPriceUnitLength)]
    public string PriceUnit { get; set; }

    public Guid? CommunicationThreadId { get; set; }

    public long? SenderUserId { get; set; }

    public Guid? MessageTemplateId { get; set; }

    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public string Media1 { get; set; }

    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public string Media2 { get; set; }

    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public string Media3 { get; set; }

    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public string Media4 { get; set; }

    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public string Media5 { get; set; }

    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public string Media6 { get; set; }

    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public string Media7 { get; set; }

    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public string Media8 { get; set; }

    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public string Media9 { get; set; }

    [StringLength(TextMessageConsts.MaxMedia, MinimumLength = TextMessageConsts.MinMedia)]
    public string Media10 { get; set; }

}