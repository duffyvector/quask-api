using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;
using vectorapp.Enums;

namespace vectorapp.Chat.Dtos;

public class CreateOrEditChatMessageDto : EntityDto<Guid?>
{

    public ChatConversationState StateAtSend { get; set; }

    public string Content { get; set; }

    [Required]
    [StringLength(ChatMessageConsts.MaxMessageRoleLength, MinimumLength = ChatMessageConsts.MinMessageRoleLength)]
    public string MessageRole { get; set; }

    public Guid? ChatSessionId { get; set; }

    public Guid? DatasetId { get; set; }

}