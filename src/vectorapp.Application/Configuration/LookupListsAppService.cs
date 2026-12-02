using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Abp.EntityFrameworkCore;
using vectorapp.Configuration.Exporting;
using vectorapp.Exporting;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Abp.UI;
using vectorapp.Storage;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Text.Json;
using Dapper;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using vectorapp.EntityFrameworkCore;
using vectorapp.ReferenceData;

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_LookupLists)]
public class LookupListsAppService(

                IRepository<LookupList, Guid> lookupListRepository

                    , IDbContextProvider<vectorappDbContext> dbContextProvider

                    , ILookupListsExcelExporter lookupListsExcelExporter
                    , IReferenceDataCacheManager referenceDataCacheManager

                )
             : vectorappAppServiceBase, ILookupListsAppService
{

    private readonly IRepository<LookupList, Guid> _lookupListRepository = lookupListRepository;

    private readonly IDbContextProvider<vectorappDbContext> _dbContextProvider = dbContextProvider;

    private readonly ILookupListsExcelExporter _lookupListsExcelExporter = lookupListsExcelExporter;
    private readonly IReferenceDataCacheManager _referenceDataCacheManager = referenceDataCacheManager;

    public virtual async Task<PagedResultDto<GetLookupListForViewDto>> GetAll(GetAllLookupListsInput input)
    {

        var filteredLookupLists = _lookupListRepository.GetAll()
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Code.Contains(input.Filter) || e.Name.Contains(input.Filter) || e.LookupValues.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.CodeFilter), e => e.Code.Contains(input.CodeFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                        .WhereIf(input.AllowUserAdditionsFilter.HasValue && input.AllowUserAdditionsFilter > -1, e => (input.AllowUserAdditionsFilter == 1 && e.AllowUserAdditions) || (input.AllowUserAdditionsFilter == 0 && !e.AllowUserAdditions))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.LookupValuesFilter), e => e.LookupValues.Contains(input.LookupValuesFilter));

        var pagedAndFilteredLookupLists = filteredLookupLists
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var lookupLists = from o in pagedAndFilteredLookupLists
                          select new
                          {

                              o.Code,
                              o.Name,
                              o.AllowUserAdditions,
                              o.MaxValueLength,
                              o.LookupValues,
                              Id = o.Id
                          };

        var totalCount = await filteredLookupLists.CountAsync();

        var dbList = await lookupLists.ToListAsync();
        var results = new List<GetLookupListForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetLookupListForViewDto()
            {
                LookupList = new LookupListDto
                {

                    Code = o.Code,
                    Name = o.Name,
                    AllowUserAdditions = o.AllowUserAdditions,
                    MaxValueLength = o.MaxValueLength,
                    LookupValues = o.LookupValues,
                    Id = o.Id,
                }
            };

            results.Add(res);
        }

        return new PagedResultDto<GetLookupListForViewDto>(
            totalCount,
            results
        );

    }

    [AbpAuthorize(AppPermissions.Pages_LookupLists_Edit)]
    public virtual async Task<GetLookupListForEditOutput> GetLookupListForEdit(EntityDto<Guid> input)
    {
        var lookupList = await _lookupListRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetLookupListForEditOutput { LookupList = ObjectMapper.Map<CreateOrEditLookupListDto>(lookupList) };

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditLookupListDto input)
    {
        if (input.Id == null)
        {
            await Create(input);
        }
        else
        {
            await Update(input);
        }
    }

    [AbpAuthorize(AppPermissions.Pages_LookupLists_Create)]
    protected virtual async Task Create(CreateOrEditLookupListDto input)
    {
        EnsureLookupValuesWithinMaxLength(input.LookupValues, input.MaxValueLength);

        var lookupList = ObjectMapper.Map<LookupList>(input);

        if (AbpSession.TenantId != null)
        {
            lookupList.TenantId = (int?)AbpSession.TenantId;
        }

        await _lookupListRepository.InsertAsync(lookupList);
        await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);

    }

    [AbpAuthorize(AppPermissions.Pages_LookupLists_Edit)]
    protected virtual async Task Update(CreateOrEditLookupListDto input)
    {
        EnsureLookupValuesWithinMaxLength(input.LookupValues, input.MaxValueLength);

        var lookupList = await _lookupListRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, lookupList);
        await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);

    }

    [AbpAuthorize(AppPermissions.Pages_LookupLists_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _lookupListRepository.DeleteAsync(input.Id);
        await _referenceDataCacheManager.BumpVersionAndInvalidateAsync(AbpSession.TenantId);
    }

    public virtual async Task<GetLookupListRemovedValuesUsageOutput> GetRemovedValuesUsage(GetLookupListRemovedValuesUsageInput input)
    {
        var lookupList = await _lookupListRepository.FirstOrDefaultAsync(input.LookupListId)
            ?? throw new UserFriendlyException("Lookup list not found.");

        var existingValues = ParseLookupValues(lookupList.LookupValues);
        var proposedValues = ParseLookupValues(input.ProposedLookupValues);
        var removedValues = existingValues
            .Except(proposedValues, System.StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (removedValues.Count == 0)
        {
            return new GetLookupListRemovedValuesUsageOutput
            {
                HasInUseValues = false,
                Message = "No values are being removed."
            };
        }

        var (tableName, columnName, hasTenantId, hasIsDeleted) = await ResolveLookupUsageTargetAsync(lookupList.Code);
        var usage = await GetUsageForValuesAsync(tableName, columnName, removedValues, hasTenantId, hasIsDeleted);

        return new GetLookupListRemovedValuesUsageOutput
        {
            Values = usage,
            HasInUseValues = usage.Any(v => v.IsInUse),
            Message = usage.Any(v => v.IsInUse)
                ? "Some removed values are already in use."
                : "Removed values are not currently in use."
        };
    }

    public virtual async Task<FileDto> GetLookupListsToExcel(GetAllLookupListsForExcelInput input)
    {

        var filteredLookupLists = (await _lookupListRepository.GetAllReadonlyAsync())
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Code.Contains(input.Filter) || e.Name.Contains(input.Filter) || e.LookupValues.Contains(input.Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.CodeFilter), e => e.Code.Contains(input.CodeFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                    .WhereIf(input.AllowUserAdditionsFilter.HasValue && input.AllowUserAdditionsFilter > -1, e => (input.AllowUserAdditionsFilter == 1 && e.AllowUserAdditions) || (input.AllowUserAdditionsFilter == 0 && !e.AllowUserAdditions))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.LookupValuesFilter), e => e.LookupValues.Contains(input.LookupValuesFilter));

        var query = (from o in filteredLookupLists
                     select new GetLookupListForViewDto()
                     {
                         LookupList = new LookupListDto
                         {
                             Code = o.Code,
                             Name = o.Name,
                             AllowUserAdditions = o.AllowUserAdditions,
                             LookupValues = o.LookupValues,
                             Id = o.Id
                         }
                     });

        var lookupListListDtos = await query.ToListAsync();

        return await _lookupListsExcelExporter.ExportToFile(lookupListListDtos, input.SelectedColumns);
    }

    public async Task<List<string>> GetLookupListExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<LookupListDto>());
    }

    private static readonly Regex _valueSplitRegex = new("[\\r\\n,;]+", RegexOptions.Compiled);

    private static List<string> ParseLookupValues(string lookupValues)
    {
        if (string.IsNullOrWhiteSpace(lookupValues))
            return new List<string>();

        if (TryParseLookupValuesFromJson(lookupValues, out var jsonValues))
            return jsonValues;

        return _valueSplitRegex
            .Split(lookupValues)
            .Select(value => value?.Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool TryParseLookupValuesFromJson(string lookupValues, out List<string> values)
    {
        values = null;

        var trimmed = lookupValues.Trim();
        if (!(trimmed.StartsWith("[") || trimmed.StartsWith("{")))
            return false;

        try
        {
            using var doc = JsonDocument.Parse(trimmed);
            var extracted = new List<string>();

            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var element in doc.RootElement.EnumerateArray())
                {
                    var value = ExtractLookupValueFromJsonElement(element);
                    if (!string.IsNullOrWhiteSpace(value))
                        extracted.Add(value.Trim());
                }
            }
            else
            {
                var value = ExtractLookupValueFromJsonElement(doc.RootElement);
                if (!string.IsNullOrWhiteSpace(value))
                    extracted.Add(value.Trim());
            }

            values = extracted
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string ExtractLookupValueFromJsonElement(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.String)
            return element.GetString();

        if (element.ValueKind != JsonValueKind.Object)
            return null;

        if (TryGetJsonString(element, "value", out var value))
            return value;

        if (TryGetJsonString(element, "displayName", out var displayName))
            return displayName;

        if (TryGetJsonString(element, "label", out var label))
            return label;

        if (TryGetJsonString(element, "name", out var name))
            return name;

        return null;
    }

    private static bool TryGetJsonString(JsonElement element, string propertyName, out string value)
    {
        value = null;

        foreach (var property in element.EnumerateObject())
        {
            if (!property.Name.Equals(propertyName, StringComparison.OrdinalIgnoreCase))
                continue;

            if (property.Value.ValueKind == JsonValueKind.String)
            {
                value = property.Value.GetString();
                return true;
            }

            if (property.Value.ValueKind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
            {
                value = property.Value.ToString();
                return true;
            }
        }

        return false;
    }

    private static void EnsureLookupValuesWithinMaxLength(string lookupValues, int? maxValueLength)
    {
        if (!maxValueLength.HasValue)
            return;

        var invalidValues = ParseLookupValues(lookupValues)
            .Where(value => value.Length > maxValueLength.Value)
            .Take(5)
            .ToList();

        if (invalidValues.Count == 0)
            return;

        var sample = string.Join(", ", invalidValues.Select(value => $"'{value}'"));
        throw new UserFriendlyException(
            $"One or more lookup values exceed MaxValueLength ({maxValueLength.Value}). Examples: {sample}.");
    }

    private async Task<(string TableName, string ColumnName, bool HasTenantId, bool HasIsDeleted)> ResolveLookupUsageTargetAsync(string lookupCode)
    {
        if (string.IsNullOrWhiteSpace(lookupCode))
            throw new UserFriendlyException("Lookup list code is required to check value usage. Use format 'Entity.Field'.");

        var parts = lookupCode
            .Split('.', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries);

        if (parts.Length != 2)
            throw new UserFriendlyException("Lookup list code must be in 'Entity.Field' format to check value usage.");

        var entityName = parts[0];
        var fieldName = parts[1];

        var dbContext = await _dbContextProvider.GetDbContextAsync();
        var entityType = dbContext.Model.GetEntityTypes()
            .FirstOrDefault(t => t.ClrType.Name.Equals(entityName, System.StringComparison.OrdinalIgnoreCase));

        if (entityType == null)
            throw new UserFriendlyException($"Could not resolve entity '{entityName}' from lookup code '{lookupCode}'.");

        var tableName = entityType.GetTableName();
        if (string.IsNullOrWhiteSpace(tableName))
            throw new UserFriendlyException($"Could not resolve table for entity '{entityName}'.");

        var storeObject = StoreObjectIdentifier.Table(tableName, entityType.GetSchema());
        var property = entityType.GetProperties()
            .FirstOrDefault(p => p.Name.Equals(fieldName, System.StringComparison.OrdinalIgnoreCase));

        if (property == null)
            throw new UserFriendlyException($"Could not resolve field '{fieldName}' on entity '{entityName}'.");

        var columnName = property.GetColumnName(storeObject);
        if (string.IsNullOrWhiteSpace(columnName))
            throw new UserFriendlyException($"Could not resolve database column for field '{fieldName}' on entity '{entityName}'.");

        var hasTenantId = entityType.GetProperties().Any(p => p.Name == "TenantId");
        var hasIsDeleted = entityType.GetProperties().Any(p => p.Name == "IsDeleted");

        return (tableName, columnName, hasTenantId, hasIsDeleted);
    }

    private async Task<List<LookupListRemovedValueUsageDto>> GetUsageForValuesAsync(
        string tableName,
        string columnName,
        List<string> values,
        bool hasTenantId,
        bool hasIsDeleted)
    {
        var dbContext = await _dbContextProvider.GetDbContextAsync();
        var connection = dbContext.Database.GetDbConnection();
        var dbTransaction = dbContext.Database.CurrentTransaction?.GetDbTransaction();
        var wasOpen = connection.State == ConnectionState.Open;

        if (!wasOpen)
            await connection.OpenAsync();

        try
        {
            var whereParts = new List<string> { $"[{columnName}] = @value" };

            if (hasIsDeleted)
                whereParts.Add("[IsDeleted] = 0");

            if (hasTenantId)
            {
                if (AbpSession.TenantId.HasValue)
                    whereParts.Add("[TenantId] = @tenantId");
                else
                    whereParts.Add("[TenantId] IS NULL");
            }

            var sql = $"SELECT COUNT(1) FROM [{tableName}] WHERE {string.Join(" AND ", whereParts)}";

            var results = new List<LookupListRemovedValueUsageDto>();
            foreach (var value in values)
            {
                var usageCount = await connection.ExecuteScalarAsync<int>(
                    sql,
                    new { value, tenantId = AbpSession.TenantId },
                    transaction: dbTransaction);

                results.Add(new LookupListRemovedValueUsageDto
                {
                    Value = value,
                    UsageCount = usageCount
                });
            }

            return results;
        }
        finally
        {
            if (!wasOpen)
                await connection.CloseAsync();
        }
    }

}