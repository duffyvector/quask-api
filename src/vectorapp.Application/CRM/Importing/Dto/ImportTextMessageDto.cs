using vectorapp.crm;
using vectorapp.Authorization.Users;
using vectorapp.Configuration;

using System;
using Abp.AutoMapper;
using vectorapp.DataImporting.Excel;
using vectorapp.crm.Dtos;

namespace vectorapp.crm.Importing.Dto;

[AutoMapTo(typeof(TextMessage))]
public class ImportTextMessageDto : ImportFromExcelDto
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
    public string CommunicationThreadContactPhoneNumber { get; set; }

    public string UserName { get; set; }

    public string MessageTemplateName { get; set; }

    public Guid? CommunicationThreadId { get; set; }
    public long? SenderUserId { get; set; }
    public Guid? MessageTemplateId { get; set; }
}