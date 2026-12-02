using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;

namespace vectorapp.crm.Dtos;

public class GetAllCommunicationThreadsForExcelInput : IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
    public string ContactPhoneNumberFilter { get; set; }

    public DateTime? MaxLastMessageDtmFilter { get; set; }
    public DateTime? MinLastMessageDtmFilter { get; set; }

    public string MessageTemplateNameFilter { get; set; }
    public Guid? MessageTemplateIdFilter { get; set; }

    public string ContactFirstNameFilter { get; set; }
    public Guid? ContactIdFilter { get; set; }

    public string ContactInformationDisplayPropertyFilter { get; set; }
    public Guid? ContactInformationIdFilter { get; set; }

}