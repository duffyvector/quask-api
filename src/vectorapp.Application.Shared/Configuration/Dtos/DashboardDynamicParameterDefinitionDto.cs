using System.Collections.Generic;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// One dynamic filter on a dashboard. Stored as JSON array in <see cref="MyDashboard.DynamicParameter"/>.
/// </summary>
public class DashboardDynamicParameterDefinitionDto
{
    /// <summary>Display label (e.g. "State").</summary>
    public string Name { get; set; }

    /// <summary>SQL parameter name without @ (e.g. "State" → binds @State).</summary>
    public string SqlParameter { get; set; }

    /// <summary>"list", "date", "string", or "number" (case-insensitive).</summary>
    public string Type { get; set; }

    /// <summary>For Type=list: dropdown options.</summary>
    public List<DashboardDynamicParameterStaticItemDto> StaticList { get; set; }

    /// <summary>Optional default when My Dashboards loads (ISO date for date type; option value for list; text for string/number).</summary>
    public string DefaultValue { get; set; }
}

public class DashboardDynamicParameterStaticItemDto
{
    public string Value { get; set; }
    public string Label { get; set; }
}
