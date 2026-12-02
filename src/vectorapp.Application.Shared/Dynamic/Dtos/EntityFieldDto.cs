namespace vectorapp.Dynamic.Dtos;

/// <summary>
/// Describes a single field on an entity as exposed by the dynamic query system.
/// Returned by GetEntitySchema and used by the frontend to build filter UIs,
/// column pickers, and search boxes.
/// </summary>
public class EntityFieldDto
{
    /// <summary>Field name (camelCase). Used in DynamicQueryInput.Fields and DynamicFilterClause.Field.</summary>
    public string Name { get; set; }

    /// <summary>Human-readable label for UI display.</summary>
    public string DisplayName { get; set; }

    /// <summary>
    /// Data type for UI control selection.
    /// Values: "string", "boolean", "datetime", "guid", "number", "collection".
    /// </summary>
    public string DataType { get; set; }

    /// <summary>
    /// Optional frontend rendering hint.
    /// Examples: "date", "datetime", "currency", "percent", "number".
    /// </summary>
    public string UiHint { get; set; }

    /// <summary>
    /// Optional frontend format token/pattern for display.
    /// Examples: "yyyy-MM-dd", "N2", "C2".
    /// </summary>
    public string Format { get; set; }

    /// <summary>
    /// True if this field can be used in a DynamicFilterClause.
    /// </summary>
    public bool IsFilterable { get; set; }

    /// <summary>
    /// True if this field can be used in the Sorting expression.
    /// </summary>
    public bool IsSortable { get; set; }

    /// <summary>
    /// True if this field participates in the generic Filter OR search expansion.
    /// Only string fields are eligible. Mirrors the existing ABP GetAll Filter pattern.
    /// </summary>
    public bool IsSearchable { get; set; }

    /// <summary>
    /// Item display metadata when DataType is "collection"; otherwise null.
    /// </summary>
    public EntityCollectionFieldDto Collection { get; set; }
}
