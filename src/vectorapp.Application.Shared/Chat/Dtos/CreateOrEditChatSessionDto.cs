using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;
using vectorapp.Enums;

namespace vectorapp.Chat.Dtos;

public class CreateOrEditChatSessionDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(ChatSessionConsts.MaxChatIntentTypeLength, MinimumLength = ChatSessionConsts.MinChatIntentTypeLength)]
    public string ChatIntentType { get; set; }

    public ChatConversationState ConversationState { get; set; }

    [StringLength(ChatSessionConsts.MaxPageURLLength, MinimumLength = ChatSessionConsts.MinPageURLLength)]
    public string PageURL { get; set; }

    public DateTime LastActivityAt { get; set; }

    public DateTime EndedAt { get; set; }

    [StringLength(ChatSessionConsts.MaxUserAgentLength, MinimumLength = ChatSessionConsts.MinUserAgentLength)]
    public string UserAgent { get; set; }

    [StringLength(ChatSessionConsts.MaxNameLength, MinimumLength = ChatSessionConsts.MinNameLength)]
    public string Name { get; set; }

    [StringLength(ChatSessionConsts.MaxPhoneLength, MinimumLength = ChatSessionConsts.MinPhoneLength)]
    public string Phone { get; set; }

    [StringLength(ChatSessionConsts.MaxEmailLength, MinimumLength = ChatSessionConsts.MinEmailLength)]
    public string Email { get; set; }

    public bool TCPA { get; set; }

    [StringLength(ChatSessionConsts.MaxPostalCodeLength, MinimumLength = ChatSessionConsts.MinPostalCodeLength)]
    public string PostalCode { get; set; }

    [StringLength(ChatSessionConsts.MaxCountyLength, MinimumLength = ChatSessionConsts.MinCountyLength)]
    public string County { get; set; }

    [StringLength(ChatSessionConsts.MaxStateLength, MinimumLength = ChatSessionConsts.MinStateLength)]
    public string State { get; set; }

    public Guid DatasetId { get; set; }

    public Guid? ContactId { get; set; }

}