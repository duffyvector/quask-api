using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;

namespace vectorapp.Configuration.Dtos;

public class GetAllImportTemplatesForExcelInput : IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
    public string NameFilter { get; set; }

    public string DescriptionFilter { get; set; }

    public string FileTypeFilter { get; set; }

    public string TargetTableNameFilter { get; set; }

    public int? ActiveFilter { get; set; }

}