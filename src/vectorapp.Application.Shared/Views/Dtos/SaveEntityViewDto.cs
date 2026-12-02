using System;

namespace vectorapp.Views.Dtos;

/// <summary>
/// Input DTO for creating or updating a saved entity view.
/// </summary>
public class SaveEntityViewDto
{
    /// <summary>Null when creating a new view; set when updating an existing one.</summary>
    public Guid? Id { get; set; }

    public string EntityName { get; set; }

    public string Name { get; set; }

    public bool IsDefault { get; set; }

    /// <summary>True to share this view with all users in the tenant.</summary>
    public bool IsPublic { get; set; }

    /// <summary>
    /// JSON array of column configs: [{ "field": "name", "displayName": "Name", "width": 150, "order": 0 }]
    /// </summary>
    public string ColumnsJson { get; set; }

    /// <summary>
    /// JSON array of DynamicFilterClause objects to save with this view.
    /// </summary>
    public string FiltersJson { get; set; }

    /// <summary>Sort expression e.g. "name asc".</summary>
    public string Sorting { get; set; }
}
