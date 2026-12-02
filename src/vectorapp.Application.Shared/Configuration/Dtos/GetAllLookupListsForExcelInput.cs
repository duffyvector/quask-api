using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;

namespace vectorapp.Configuration.Dtos;

public class GetAllLookupListsForExcelInput : IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
    public string CodeFilter { get; set; }

    public string NameFilter { get; set; }

    public int? AllowUserAdditionsFilter { get; set; }

    public string LookupValuesFilter { get; set; }

}