using System.Collections.Generic;

namespace vectorapp.DataExporting;

public interface IExcelColumnSelectionInput
{
    List<string> SelectedColumns { get; set; }
}

