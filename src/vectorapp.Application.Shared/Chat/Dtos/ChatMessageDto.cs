using System;
using Abp.Application.Services.Dto;
using vectorapp.Enums;

namespace vectorapp.Chat.Dtos;

public class ChatMessageDto : EntityDto<Guid>
{
    public ChatConversationState StateAtSend { get; set; }

    public string Content { get; set; }

    public string MessageRole { get; set; }

    public Guid? ChatSessionId { get; set; }

    public Guid? DatasetId { get; set; }

}