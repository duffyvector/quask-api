using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;

namespace vectorapp.Chat.Dtos;

public class GetAllChatSessionsForExcelInput : IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
    public string ChatIntentTypeFilter { get; set; }

    public int? ConversationStateFilter { get; set; }

    public string PageURLFilter { get; set; }

    public DateTime? MaxLastActivityAtFilter { get; set; }
    public DateTime? MinLastActivityAtFilter { get; set; }

    public DateTime? MaxEndedAtFilter { get; set; }
    public DateTime? MinEndedAtFilter { get; set; }

    public string UserAgentFilter { get; set; }

    public string NameFilter { get; set; }

    public string PhoneFilter { get; set; }

    public string EmailFilter { get; set; }

    public int? TCPAFilter { get; set; }

    public string PostalCodeFilter { get; set; }

    public string CountyFilter { get; set; }

    public string StateFilter { get; set; }

    public string DatasetNameFilter { get; set; }
    public Guid DatasetIdFilter { get; set; }

    public Guid? ContactIdFilter { get; set; }

}