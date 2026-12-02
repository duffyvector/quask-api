using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;

namespace vectorapp.Configuration.Dtos;

public class GetAllConnectionsForExcelInput : IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
    public string NameFilter { get; set; }

    public string ConfigurationFilter { get; set; }

    public string ConnectionTypeFilter { get; set; }

}