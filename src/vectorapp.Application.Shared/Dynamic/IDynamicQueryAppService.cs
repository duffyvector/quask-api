using System.Threading.Tasks;
using Abp.Application.Services;
using vectorapp.Dynamic.Dtos;
using vectorapp.Dto;

namespace vectorapp.Dynamic;

public interface IDynamicQueryAppService : IApplicationService
{
    /// <summary>
    /// Executes a dynamic query against a registered entity.
    /// Applies the generic Filter (OR search across IsSearchable fields),
    /// structured Filters (AND clauses), sorting, and paging.
    /// Returns only the requested Fields as a list of dictionaries.
    /// Permission is enforced per entity from the EntityRegistry.
    /// </summary>
    Task<DynamicQueryResult> GetAll(DynamicQueryInput input);

    /// <summary>
    /// Returns the schema for a registered entity — the available fields,
    /// their data types, and which flags (IsFilterable, IsSortable, IsSearchable) apply.
    /// Used by the frontend to build filter UIs, column pickers, and search boxes.
    /// </summary>
    Task<EntitySchemaDto> GetEntitySchema(string entityName);

    Task<FileDto> GetToExcel(DynamicQueryExportInput input);
}
