using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Chat.Dtos;

public class GetChatSessionForEditOutput
{
    public CreateOrEditChatSessionDto ChatSession { get; set; }

    public string DatasetName { get; set; }

}