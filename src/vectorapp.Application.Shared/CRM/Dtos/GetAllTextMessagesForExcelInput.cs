using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;

namespace vectorapp.crm.Dtos;

public class GetAllTextMessagesForExcelInput : IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
    public string AuthorTypeFilter { get; set; }

    public string PurposeFilter { get; set; }

    public Guid? ClientRequestIdFilter { get; set; }

    public string DispatchStatusFilter { get; set; }

    public DateTime? MaxScheduleForDtmFilter { get; set; }
    public DateTime? MinScheduleForDtmFilter { get; set; }

    public DateTime? MaxOccurredAtDtmFilter { get; set; }
    public DateTime? MinOccurredAtDtmFilter { get; set; }

    public DateTime? MaxDeliveredAtDtmFilter { get; set; }
    public DateTime? MinDeliveredAtDtmFilter { get; set; }

    public string AttachmentsJsonFilter { get; set; }

    public string DispatchErrorFilter { get; set; }

    public string SidFilter { get; set; }

    public string AccountSidFilter { get; set; }

    public string MessagingServiceSidFilter { get; set; }

    public string FromNumberFilter { get; set; }

    public string ToNumberFilter { get; set; }

    public string BodyFilter { get; set; }

    public string DirectionFilter { get; set; }

    public string StatusFilter { get; set; }

    public int? MaxNumSegmentsFilter { get; set; }
    public int? MinNumSegmentsFilter { get; set; }

    public int? MaxNumMediaFilter { get; set; }
    public int? MinNumMediaFilter { get; set; }

    public DateTime? MaxSentDtmFilter { get; set; }
    public DateTime? MinSentDtmFilter { get; set; }

    public int? MaxErrorCodeFilter { get; set; }
    public int? MinErrorCodeFilter { get; set; }

    public string ErrorMessageFilter { get; set; }

    public decimal? MaxPriceFilter { get; set; }
    public decimal? MinPriceFilter { get; set; }

    public string PriceUnitFilter { get; set; }

    public string CommunicationThreadContactPhoneNumberFilter { get; set; }
    public Guid? CommunicationThreadIdFilter { get; set; }

    public string UserNameFilter { get; set; }
    public long? SenderUserIdFilter { get; set; }

    public string MessageTemplateNameFilter { get; set; }
    public Guid? MessageTemplateIdFilter { get; set; }

}