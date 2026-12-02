using System.Collections.Generic;

namespace vectorapp.Dynamic.Dtos;

/// <summary>
/// Describes the queryable schema for a registered entity.
/// Returned by IDynamicQueryAppService.GetEntitySchema.
/// Used by the frontend to build filter UIs, column pickers, and search boxes.
/// </summary>
public class EntitySchemaDto
{
    public string EntityName { get; set; }

    /// <summary>All fields available for this entity in the dynamic query system.</summary>
    public List<EntityFieldDto> Fields { get; set; } = new();
}
