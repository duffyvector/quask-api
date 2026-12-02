using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;

namespace vectorapp.Chat.Dtos;

public class GetAllChatMessagesForExcelInput : IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
    public int? StateAtSendFilter { get; set; }

    public string ContentFilter { get; set; }

    public string MessageRoleFilter { get; set; }

    public string ChatSessionNameFilter { get; set; }
    public Guid? ChatSessionIdFilter { get; set; }

    public string DatasetNameFilter { get; set; }
    public Guid? DatasetIdFilter { get; set; }

}