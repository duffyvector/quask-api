using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;

namespace vectorapp.Configuration.Dtos;

public class GetAllImportErrorsForExcelInput : IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
    public long? MaxRowNumberFilter { get; set; }
    public long? MinRowNumberFilter { get; set; }

    public string ErrorMessageFilter { get; set; }

    public string RowDataFilter { get; set; }

    public string ImportJobFilenameFilter { get; set; }
    public Guid? ImportJobIdFilter { get; set; }

}