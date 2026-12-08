using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Chat.Dtos;

public class GetAllChatMessagesInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public int? StateAtSendFilter { get; set; }

    public string ContentFilter { get; set; }

    public string MessageRoleFilter { get; set; }

    public string ChatSessionNameFilter { get; set; }

    public Guid? DatasetIdFilter { get; set; }

    public Guid? ChatSessionIdFilter { get; set; }

}