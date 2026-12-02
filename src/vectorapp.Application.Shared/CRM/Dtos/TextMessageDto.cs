using System;
using Abp.Application.Services.Dto;

namespace vectorapp.crm.Dtos;

public class TextMessageDto : EntityDto<Guid>
{
    public string AuthorType { get; set; }

    public string Purpose { get; set; }

    public Guid ClientRequestId { get; set; }

    public string DispatchStatus { get; set; }

    public DateTime ScheduleForDtm { get; set; }

    public DateTime OccurredAtDtm { get; set; }

    public DateTime DeliveredAtDtm { get; set; }

    public string AttachmentsJson { get; set; }

    public string DispatchError { get; set; }

    public string Sid { get; set; }

    public string AccountSid { get; set; }

    public string MessagingServiceSid { get; set; }

    public string FromNumber { get; set; }

    public string ToNumber { get; set; }

    public string Body { get; set; }

    public string Direction { get; set; }

    public string Status { get; set; }

    public int NumSegments { get; set; }

    public int NumMedia { get; set; }

    public DateTime SentDtm { get; set; }

    public int ErrorCode { get; set; }

    public string ErrorMessage { get; set; }

    public decimal Price { get; set; }

    public string PriceUnit { get; set; }

    public Guid? CommunicationThreadId { get; set; }

    public long? SenderUserId { get; set; }

    public Guid? MessageTemplateId { get; set; }

    public string Media1 { get; set; }

    public string Media2 { get; set; }

    public string Media3 { get; set; }

    public string Media4 { get; set; }

    public string Media5 { get; set; }

    public string Media6 { get; set; }

    public string Media7 { get; set; }

    public string Media8 { get; set; }

    public string Media9 { get; set; }

    public string Media10 { get; set; }

}