using vectorapp.Chat;
using vectorapp.Configuration;

using vectorapp.Enums;

using System;
using Abp.AutoMapper;
using vectorapp.DataImporting.Excel;
using vectorapp.Chat.Dtos;

namespace vectorapp.Chat.Importing.Dto;

[AutoMapTo(typeof(ChatMessage))]
public class ImportChatMessageDto : ImportFromExcelDto
{
    public ChatConversationState StateAtSend { get; set; }
    public string Content { get; set; }
    public string MessageRole { get; set; }
    public string ChatSessionName { get; set; }

    public string DatasetName { get; set; }

    public Guid? ChatSessionId { get; set; }
    public Guid? DatasetId { get; set; }
}