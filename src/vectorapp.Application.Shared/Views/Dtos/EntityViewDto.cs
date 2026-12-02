using System;

namespace vectorapp.Views.Dtos;

/// <summary>
/// Read DTO for a saved entity view — returned by GetViewsForEntity.
/// </summary>
public class EntityViewDto
{
    public Guid Id { get; set; }

    public string EntityName { get; set; }

    public string Name { get; set; }

    public bool IsDefault { get; set; }

    /// <summary>True if this view is visible to all users in the tenant.</summary>
    public bool IsPublic { get; set; }

    /// <summary>
    /// JSON array of column configs: [{ "field": "name", "displayName": "Name", "width": 150, "order": 0 }]
    /// </summary>
    public string ColumnsJson { get; set; }

    /// <summary>
    /// JSON array of DynamicFilterClause objects saved with this view.
    /// </summary>
    public string FiltersJson { get; set; }

    /// <summary>Sort expression e.g. "name asc".</summary>
    public string Sorting { get; set; }

    /// <summary>Owner user ID. Null for system-created views.</summary>
    public long? UserId { get; set; }

    /// <summary>The user ID that created this view (from FullAuditedEntity).</summary>
    public long? CreatorUserId { get; set; }
}
