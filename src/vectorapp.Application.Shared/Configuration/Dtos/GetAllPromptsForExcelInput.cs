using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;

namespace vectorapp.Configuration.Dtos;

public class GetAllPromptsForExcelInput : IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
    public string UserPromptFilter { get; set; }

    public string DatasetNameFilter { get; set; }
    public Guid? DatasetIdFilter { get; set; }

}