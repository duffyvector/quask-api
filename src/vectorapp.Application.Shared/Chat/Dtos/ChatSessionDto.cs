using System;
using Abp.Application.Services.Dto;
using vectorapp.Enums;

namespace vectorapp.Chat.Dtos;

public class ChatSessionDto : EntityDto<Guid>
{
    public string ChatIntentType { get; set; }

    public ChatConversationState ConversationState { get; set; }

    public string PageURL { get; set; }

    public DateTime LastActivityAt { get; set; }

    public DateTime EndedAt { get; set; }

    public string UserAgent { get; set; }

    public string Name { get; set; }

    public string Phone { get; set; }

    public string Email { get; set; }

    public bool TCPA { get; set; }

    public string PostalCode { get; set; }

    public string County { get; set; }

    public string State { get; set; }

    public Guid DatasetId { get; set; }

    public Guid? ContactId { get; set; }

}