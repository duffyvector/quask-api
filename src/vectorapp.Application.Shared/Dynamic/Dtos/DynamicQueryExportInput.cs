using System;

namespace vectorapp.Dynamic.Dtos;

public class DynamicQueryExportInput : DynamicQueryInput
{
    /// <summary>
    /// Optional saved view ID. When provided, view columns/filters/sorting are used as defaults.
    /// </summary>
    public Guid? ViewId { get; set; }

    /// <summary>
    /// Optional export file name. Defaults to {EntityName}_{timestamp}.xlsx.
    /// </summary>
    public string FileName { get; set; }
}
