using System.Collections.Generic;
using Abp.Application.Services.Dto;

namespace vectorapp.Dynamic.Dtos;

/// <summary>
/// Input for the generic dynamic query endpoint.
/// Extends PagedAndSortedResultRequestDto to inherit SkipCount, MaxResultCount, and Sorting.
/// </summary>
public class DynamicQueryInput : PagedAndSortedResultRequestDto
{
    /// <summary>
    /// The registered entity name to query. E.g. "ExportJob", "Connection".
    /// Must match a key in the EntityRegistry.
    /// </summary>
    public string EntityName { get; set; }

    /// <summary>
    /// Optional list of field names to return. Empty or null means return all allowed fields.
    /// Field names must exist in the entity's registry allowlist.
    /// </summary>
    public List<string> Fields { get; set; } = new();

    /// <summary>
    /// Generic search string. Applied as OR CONTAINS across all fields marked
    /// IsSearchable = true in the registry. Mirrors the existing ABP GetAll Filter pattern.
    /// Leave empty to skip the generic search.
    /// </summary>
    public string Filter { get; set; }

    /// <summary>
    /// Structured per-field filter clauses. Each clause is ANDed together and ANDed
    /// on top of the generic Filter expansion.
    /// </summary>
    public List<DynamicFilterClause> Filters { get; set; } = new();
}
