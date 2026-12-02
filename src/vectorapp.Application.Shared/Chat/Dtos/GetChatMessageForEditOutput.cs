using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Chat.Dtos;

public class GetChatMessageForEditOutput
{
    public CreateOrEditChatMessageDto ChatMessage { get; set; }

    public string ChatSessionName { get; set; }

    public string DatasetName { get; set; }

}