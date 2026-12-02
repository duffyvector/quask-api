using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;

namespace vectorapp.Configuration.Dtos;

public class GetAllMessageTemplatesForExcelInput : IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
    public string MessageFilter { get; set; }

    public string CategoryFilter { get; set; }

    public Guid? TemplateRecordTypeIdFilter { get; set; }

    public string NameFilter { get; set; }

    public int? DisabledFilter { get; set; }

}