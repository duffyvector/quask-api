using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.IO;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Linq.Dynamic.Core.Exceptions;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Abp.AspNetZeroCore.Net;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.EntityFrameworkCore;
using Abp.Domain.Uow;
using Abp.Runtime.Validation;
using Abp.UI;
using Dapper;
using MiniExcelLibs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.AspNetCore.Mvc;
using vectorapp.Configuration;
using vectorapp.Dynamic.Dtos;
using vectorapp.Dto;
using vectorapp.EntityFrameworkCore;
using vectorapp.Storage;

namespace vectorapp.Dynamic;

/// <summary>
/// Generic dynamic query service. Executes filtered, projected, paged queries
/// against any registered entity using a two-phase approach:
///   Phase 1 — EF Core: applies Filter + Filters + paging. ABP's soft-delete
///              and multi-tenancy filters are enforced automatically.
///   Phase 2 — Dapper: lightweight column projection via SELECT [fields] WHERE Id IN @ids.
/// Security is enforced per-entity from the EntityRegistry before any query runs.
/// </summary>
[AbpAuthorize]
public class DynamicQueryAppService(
    IDbContextProvider<vectorappDbContext> dbContextProvider,
    IRepository<EntityView, Guid> entityViewRepository,
    ITempFileCacheManager tempFileCacheManager)
    : vectorappAppServiceBase, IDynamicQueryAppService
{
    private readonly IDbContextProvider<vectorappDbContext> _dbContextProvider = dbContextProvider;
    private readonly IRepository<EntityView, Guid> _entityViewRepository = entityViewRepository;
    private readonly ITempFileCacheManager _tempFileCacheManager = tempFileCacheManager;

    // Maps entity names to their SQL table names.
    // Must stay in sync with the EF Core model / DbContext DbSet names.
    private static readonly Dictionary<string, string> _tableNames =
        new(StringComparer.OrdinalIgnoreCase)
    {
        ["ExportJob"]               = "ExportJobs",
        ["Connection"]              = "Connections",
        ["ImportJob"]               = "ImportJobs",
        ["ImportTemplate"]          = "ImportTemplates",
        ["ExportJobExecution"]      = "ExportJobExecutions",
        ["EmailTemplate"]           = "EmailTemplates",
        ["EmailQueue"]              = "EmailQueues",
        ["Dataset"]                 = "Datasets",
        ["Contact"]                 = "Contacts",
        ["ContactInformation"]      = "ContactInformations",
        ["MessageTemplate"]         = "MessageTemplates",
        ["MessagingEndpoint"]       = "MessagingEndpoints",
        ["CommunicationThread"]     = "CommunicationThreads",
        ["LookupList"]              = "LookupLists",
        ["Asset"]                   = "Assets",
        ["AssetRepo"]               = "AssetRepos",
        ["HTMLTemplate"]            = "HTMLTemplates",
        ["AgentTopic"]              = "AgentTopics",
        ["AgentTopicVersion"]       = "AgentTopicVersions",
        ["Prompt"]                  = "Prompts",
        ["PanelPrompt"]             = "PanelPrompts",
        ["Panel"]                   = "Panels",
        ["Dashboard"]               = "Dashboards",
        ["KnowledgeChunk"]          = "KnowledgeChunks",
        ["ChatSession"]             = "ChatSessions",
        ["ChatMessage"]             = "ChatMessages",
        ["ImportError"]             = "ImportErrors",
        ["ImportColumnMapping"]     = "ImportColumnMappings",
        ["TemplateColumnDefinition"]= "TemplateColumnDefinitions",
        ["TemplateRecordType"]      = "TemplateRecordTypes",
        ["TextMessage"]             = "TextMessages",
        ["TextMessageOutbox"]       = "TextMessageOutboxes",
        ["PostalCode"]              = "PostalCodes",
        ["County"]                  = "Counties",
        ["Store"]                   = "Stores",
        ["Appointment"]             = "Appointments",
        ["Opportunity"]             = "Opportunities",
        ["OpportunitySource"]       = "OpportunitySources",
    };

    private static readonly Regex _fieldSearchTokenRegex = new(
        "(?<field>[A-Za-z][A-Za-z0-9_]*)\\s*:\\s*(?:(?<quoted>\"(?:\\\\.|[^\"])*\"|'(?:\\\\.|[^'])*')|(?<value>\\S+))",
        RegexOptions.Compiled);

    // Maps registry field names (camelCase) to actual DB column names (PascalCase).
    // Most are identity mappings; override here when they differ.
    private static string ToColumnName(string fieldName)
        => char.ToUpperInvariant(fieldName[0]) + fieldName[1..];

    private bool IsFieldGranted(EntityRegistration registration, EntityFieldDto field)
    {
        var collection = registration.FindCollection(field.Name);
        return collection == null ||
               string.IsNullOrWhiteSpace(collection.RequiredPermission) ||
               PermissionChecker.IsGranted(collection.RequiredPermission);
    }

    private static void ValidateSorting(string sorting, List<EntityFieldDto> accessibleFields)
    {
        if (string.IsNullOrWhiteSpace(sorting))
            return;

        foreach (var segment in sorting.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = segment.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length is < 1 or > 2)
                throw CreateValidationException($"Invalid sorting expression '{segment}'.");

            var field = accessibleFields.FirstOrDefault(candidate =>
                candidate.Name.Equals(parts[0], StringComparison.OrdinalIgnoreCase));
            if (field == null || !field.IsSortable)
                throw CreateValidationException($"Field '{parts[0]}' is not sortable.");

            if (parts.Length == 2 &&
                !parts[1].Equals("asc", StringComparison.OrdinalIgnoreCase) &&
                !parts[1].Equals("desc", StringComparison.OrdinalIgnoreCase))
            {
                throw CreateValidationException($"Invalid sort direction '{parts[1]}'.");
            }
        }
    }

    public Task<EntitySchemaDto> GetEntitySchema(string entityName)
    {
        entityName = ResolveEntityName(entityName);

        if (!EntityRegistry.TryGetRegistration(entityName, out var reg))
            throw new UserFriendlyException($"Entity '{entityName}' is not registered for dynamic queries.");

        if (!PermissionChecker.IsGranted(reg.RequiredPermission))
            throw new AbpAuthorizationException($"Permission '{reg.RequiredPermission}' is required.");

        return Task.FromResult(new EntitySchemaDto
        {
            EntityName = entityName,
            Fields = reg.Fields.Where(field => IsFieldGranted(reg, field)).ToList()
        });
    }

    [HttpPost]
    [UnitOfWork]
    public virtual async Task<DynamicQueryResult> GetAll([FromBody] DynamicQueryInput input)
    {
        // 1. Resolve and validate the entity registration
        if (string.IsNullOrWhiteSpace(input.EntityName))
            throw new UserFriendlyException("EntityName is required.");

        input.EntityName = ResolveEntityName(input.EntityName);

        if (input.SkipCount < 0)
            input.SkipCount = 0;

        if (input.MaxResultCount <= 0)
            input.MaxResultCount = 100;

        if (!EntityRegistry.TryGetRegistration(input.EntityName, out var reg))
            throw new UserFriendlyException($"Entity '{input.EntityName}' is not registered for dynamic queries.");

        // 2. Permission check
        await PermissionChecker.AuthorizeAsync(reg.RequiredPermission);

        // 3. Determine which fields to return
        var accessibleFields = reg.Fields
            .Where(field => IsFieldGranted(reg, field))
            .ToList();
        var allowedFieldNames = new HashSet<string>(
            accessibleFields.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);

        List<string> requestedFields;
        if (input.Fields == null || input.Fields.Count == 0)
        {
            requestedFields = accessibleFields.Select(f => f.Name).ToList();
        }
        else
        {
            var invalid = input.Fields.Where(f => !allowedFieldNames.Contains(f)).ToList();
            if (invalid.Any())
                throw new UserFriendlyException(
                    $"The following fields are not allowed for '{input.EntityName}': {string.Join(", ", invalid)}");

            requestedFields = input.Fields;
        }

        // 4. Validate filter field names against allowlist
        if (input.Filters != null)
        {
            foreach (var clause in input.Filters)
            {
                if (!allowedFieldNames.Contains(clause.Field))
                    throw new UserFriendlyException(
                        $"Filter field '{clause.Field}' is not allowed for '{input.EntityName}'.");

                var fieldMeta = accessibleFields.First(f =>
                    f.Name.Equals(clause.Field, StringComparison.OrdinalIgnoreCase));

                if (!fieldMeta.IsFilterable)
                    throw new UserFriendlyException(
                        $"Field '{clause.Field}' is not filterable on '{input.EntityName}'.");
            }
        }

        // 5. Build EF Core IQueryable via Dynamic LINQ — preserves ABP tenant + soft-delete filters
        var dbContext = await _dbContextProvider.GetDbContextAsync();
        ValidateSorting(input.Sorting, accessibleFields);
        (List<Guid> ids, int totalCount) idsAndCount;

        if (input.EntityName.Equals("Opportunity", StringComparison.OrdinalIgnoreCase) &&
            AbpSession.TenantId == null)
        {
            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.MayHaveTenant))
            {
                idsAndCount = await GetFilteredIdsAsync(dbContext, input, reg, accessibleFields, message => Logger.Debug(message));
            }
        }
        else
        {
            idsAndCount = await GetFilteredIdsAsync(dbContext, input, reg, accessibleFields, message => Logger.Debug(message));
        }

        var (ids, totalCount) = idsAndCount;

        if (totalCount == 0)
            return new DynamicQueryResult { TotalCount = 0, Items = new List<Dictionary<string, object>>() };

        var requestedCollections = requestedFields
            .Select(reg.FindCollection)
            .Where(collection => collection != null)
            .ToList();
        var scalarFields = requestedFields
            .Where(field => reg.FindCollection(field) == null)
            .ToList();

        // 7. Dapper projection — select only requested scalar columns WHERE Id IN @ids
        var items = await ProjectFieldsAsync(
            dbContext, input.EntityName, scalarFields, ids, AbpSession.TenantId, message => Logger.Debug(message));

        if (requestedCollections.Any())
            await AttachCollectionFieldsAsync(dbContext, items, requestedCollections, ids);

        if (!requestedFields.Contains("id", StringComparer.OrdinalIgnoreCase))
        {
            foreach (var item in items)
                item.Remove("id");
        }

        return new DynamicQueryResult
        {
            TotalCount = totalCount,
            Items = items
        };
    }

    [HttpPost]
    [UnitOfWork]
    public virtual async Task<FileDto> GetToExcel([FromBody] DynamicQueryExportInput input)
    {
        var effectiveInput = await BuildEffectiveExportInputAsync(input);
        const int pageSize = 1000;
        var allItems = new List<Dictionary<string, object>>();
        var skip = 0;
        int? totalCount = null;

        while (true)
        {
            var pageResult = await GetAll(new DynamicQueryInput
            {
                EntityName = effectiveInput.EntityName,
                Fields = effectiveInput.Fields.ToList(),
                Filter = effectiveInput.Filter,
                Filters = effectiveInput.Filters.ToList(),
                Sorting = effectiveInput.Sorting,
                SkipCount = skip,
                MaxResultCount = pageSize,
            });

            totalCount ??= pageResult.TotalCount;
            if (pageResult.Items.Count == 0)
                break;

            allItems.AddRange(pageResult.Items);
            skip += pageSize;

            if (skip >= totalCount.Value)
                break;
        }

        var rows = allItems.Select(item => item.ToDictionary(
            pair => pair.Key,
            pair => ConvertExportValue(pair.Value),
            StringComparer.OrdinalIgnoreCase)).ToList();

        var fileName = BuildExportFileName(effectiveInput.EntityName, input.FileName);
        var file = new FileDto(fileName, MimeTypeNames.ApplicationVndOpenxmlformatsOfficedocumentSpreadsheetmlSheet);

        using var stream = new MemoryStream();
        await stream.SaveAsAsync(rows);
        _tempFileCacheManager.SetFile(file.FileToken, stream.ToArray());
        return file;
    }

    private async Task<DynamicQueryInput> BuildEffectiveExportInputAsync(DynamicQueryExportInput input)
    {
        if (input == null)
            throw new UserFriendlyException("Input is required.");

        var effectiveInput = new DynamicQueryInput
        {
            EntityName = input.EntityName,
            Fields = input.Fields?.ToList() ?? new List<string>(),
            Filter = input.Filter,
            Filters = input.Filters?.ToList() ?? new List<DynamicFilterClause>(),
            Sorting = input.Sorting,
        };

        if (!input.ViewId.HasValue)
        {
            if (string.IsNullOrWhiteSpace(effectiveInput.EntityName))
                throw new UserFriendlyException("EntityName is required when ViewId is not provided.");

            return effectiveInput;
        }

        var view = await _entityViewRepository.FirstOrDefaultAsync(input.ViewId.Value)
            ?? throw new UserFriendlyException("View not found.");

        if (view.TenantId != AbpSession.TenantId)
            throw new UserFriendlyException("View is not available for the current tenant.");

        if (!view.IsPublic && view.UserId != AbpSession.UserId)
            throw new UserFriendlyException("You can only export your own private views.");

        if (string.IsNullOrWhiteSpace(effectiveInput.EntityName))
        {
            effectiveInput.EntityName = view.EntityName;
        }
        else if (!effectiveInput.EntityName.Equals(view.EntityName, StringComparison.OrdinalIgnoreCase))
        {
            throw new UserFriendlyException("EntityName does not match the selected view.");
        }

        if (!effectiveInput.Fields.Any())
            effectiveInput.Fields = ParseViewColumns(view.ColumnsJson);

        if (!effectiveInput.Filters.Any())
            effectiveInput.Filters = ParseViewFilters(view.FiltersJson);

        if (string.IsNullOrWhiteSpace(effectiveInput.Sorting))
            effectiveInput.Sorting = view.Sorting;

        return effectiveInput;
    }

    private static List<string> ParseViewColumns(string columnsJson)
    {
        if (string.IsNullOrWhiteSpace(columnsJson))
            return new List<string>();

        try
        {
            using var document = JsonDocument.Parse(columnsJson);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
                return new List<string>();

            return document.RootElement
                .EnumerateArray()
                .Where(element => element.TryGetProperty("field", out _))
                .Select(element => element.GetProperty("field").GetString())
                .Where(field => !string.IsNullOrWhiteSpace(field))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (JsonException ex)
        {
            throw CreateValidationException("Invalid ColumnsJson format on view.", ex);
        }
    }

    private static List<DynamicFilterClause> ParseViewFilters(string filtersJson)
    {
        if (string.IsNullOrWhiteSpace(filtersJson))
            return new List<DynamicFilterClause>();

        try
        {
            return JsonSerializer.Deserialize<List<DynamicFilterClause>>(
                filtersJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<DynamicFilterClause>();
        }
        catch (JsonException ex)
        {
            throw CreateValidationException("Invalid FiltersJson format on view.", ex);
        }
    }

    private static string BuildExportFileName(string entityName, string requestedFileName)
    {
        if (!string.IsNullOrWhiteSpace(requestedFileName))
        {
            return requestedFileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
                ? requestedFileName
                : $"{requestedFileName}.xlsx";
        }

        var prefix = string.IsNullOrWhiteSpace(entityName) ? "dynamic-export" : entityName;
        return $"{prefix}_{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx";
    }

    private static object ConvertExportValue(object value)
    {
        if (value == null)
            return string.Empty;

        return value is string || value.GetType().IsValueType
            ? value
            : JsonSerializer.Serialize(value);
    }

    private static string ResolveEntityName(string entityName)
    {
        if (string.IsNullOrWhiteSpace(entityName))
            return entityName;

        if (EntityRegistry.TryGetRegistration(entityName, out _))
            return entityName;

        if (entityName.EndsWith("ies", StringComparison.OrdinalIgnoreCase))
        {
            var singularY = entityName[..^3] + "y";
            if (EntityRegistry.TryGetRegistration(singularY, out _))
                return singularY;
        }

        if (entityName.EndsWith("s", StringComparison.OrdinalIgnoreCase))
        {
            var singular = entityName[..^1];
            if (EntityRegistry.TryGetRegistration(singular, out _))
                return singular;
        }

        return entityName;
    }

    // Phase 1: Use EF Core + Dynamic LINQ to get paged IDs respecting ABP filters.
    private static async Task<(List<Guid> Ids, int TotalCount)> GetFilteredIdsAsync(
        vectorappDbContext dbContext,
        DynamicQueryInput input,
        EntityRegistration reg,
        List<EntityFieldDto> accessibleFields,
        Action<string> logDebug = null)
    {
        try
        {
            // Get the DbSet as IQueryable<dynamic> using the table name
            // We work with the raw EF model via FromSqlRaw approach on the filtered set.
            // Since we can't easily get a typed IQueryable without generics here, we use
            // Dynamic LINQ on the untyped DbContext.Set approach via the entity CLR type.
            var entityType = dbContext.Model
                .GetEntityTypes()
                .FirstOrDefault(t => t.ShortName()
                    .Equals(input.EntityName, StringComparison.OrdinalIgnoreCase)
                    // Handle the Dashboard→MyDashboard name difference
                    || (input.EntityName == "Dashboard" && t.ShortName() == "MyDashboard"))
                ?.ClrType;

            if (entityType == null)
                throw new UserFriendlyException($"Entity type for '{input.EntityName}' not found in model.");

            // Validate that registry field names map to real entity properties.
            var missingEntityProps = accessibleFields
                .Where(field => reg.FindCollection(field.Name) == null)
                .Select(f => ToColumnName(f.Name))
                .Where(p => entityType.GetProperty(p, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase) == null)
                .ToList();

            if (missingEntityProps.Any())
            {
                throw CreateValidationException(
                    $"Entity '{input.EntityName}' has invalid registry field mappings: {string.Join(", ", missingEntityProps)}. " +
                    "Please update EntityRegistry field definitions.");
            }

            // Get the tracked DbSet as IQueryable
            var setMethod = typeof(DbContext)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .First(m => m.Name == nameof(DbContext.Set)
                            && m.IsGenericMethod
                            && m.GetParameters().Length == 0);

            var genericSetMethod = setMethod.MakeGenericMethod(entityType);
            var set = (IQueryable)genericSetMethod.Invoke(dbContext, null);

            // Apply generic Filter (field:value terms + OR contains across IsSearchable fields)
            if (!string.IsNullOrWhiteSpace(input.Filter))
            {
                var (fieldClauses, freeTextFilter) = ExtractFieldSpecificFilterClauses(input.Filter, accessibleFields);
                foreach (var clause in fieldClauses)
                {
                    var fieldMeta = accessibleFields.First(f =>
                        f.Name.Equals(clause.Field, StringComparison.OrdinalIgnoreCase));
                    var collection = reg.FindCollection(clause.Field);
                    set = collection == null
                        ? ApplyClause(set, ToColumnName(clause.Field), clause, fieldMeta)
                        : ApplyCollectionClause(set, clause, collection);
                }

                var searchableFields = accessibleFields.Where(f => f.IsSearchable).ToList();
                if (searchableFields.Any() && !string.IsNullOrWhiteSpace(freeTextFilter))
                {
                    var searchTerm = freeTextFilter.Contains('%')
                        ? freeTextFilter.Replace("%", string.Empty)
                        : freeTextFilter;

                    var predicateParts = new List<string>();
                    var args = new List<object> { searchTerm };

                    foreach (var field in searchableFields)
                    {
                        var collection = reg.FindCollection(field.Name);
                        if (collection == null)
                        {
                            var column = ToColumnName(field.Name);
                            predicateParts.Add($"{column} != null && {column}.Contains(@0)");
                            continue;
                        }

                        var discriminatorIndex = args.Count;
                        args.Add(collection.DiscriminatorValue);
                        predicateParts.Add(CollectionSearchPredicate(
                            collection, discriminatorIndex, 0, "contains"));
                    }

                    var predicate = string.Join(" || ", predicateParts);
                    set = set.Where(predicate, args.ToArray());
                }
            }

            // Apply structured Filters (AND clauses)
            if (input.Filters != null)
            {
                foreach (var clause in input.Filters)
                {
                    var fieldMeta = accessibleFields.First(f =>
                        f.Name.Equals(clause.Field, StringComparison.OrdinalIgnoreCase));
                    var collection = reg.FindCollection(clause.Field);
                    set = collection == null
                        ? ApplyClause(set, ToColumnName(clause.Field), clause, fieldMeta)
                        : ApplyCollectionClause(set, clause, collection);
                }
            }

            try
            {
                logDebug?.Invoke($"DynamicQuery EF SQL ({input.EntityName}): {set.ToQueryString()}");
            }
            catch
            {
                // Ignore SQL extraction errors in diagnostics path.
            }

            // Count all filtered rows before pagination.
            var totalCount = await set.Cast<object>().CountAsync();

            // Apply sorting
            var sorting = !string.IsNullOrWhiteSpace(input.Sorting) ? input.Sorting : "Id asc";
            set = set.OrderBy(sorting);

            // Page and project to ID only
            var pagedSet = set
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount);

            // Project to ID — all our entities use Guid Id
            var ids = await pagedSet
                .Select("Id")
                .Cast<Guid>()
                .ToListAsync();

            logDebug?.Invoke($"DynamicQuery page ({input.EntityName}): skip={input.SkipCount}, take={input.MaxResultCount}, total={totalCount}, returnedIds={ids.Count}");

            return (ids, totalCount);
        }
        catch (ParseException ex)
        {
            throw CreateValidationException(
                $"Invalid query syntax for entity '{input.EntityName}'. Details: {ex.Message}. " +
                "Verify field names, operators, and sorting.", ex);
        }
        catch (FormatException ex)
        {
            throw CreateValidationException(
                $"Invalid filter value format for entity '{input.EntityName}'. Details: {ex.Message}. " +
                "Verify data types for filter values.", ex);
        }
        catch (OverflowException ex)
        {
            throw CreateValidationException(
                $"Filter value is out of range for entity '{input.EntityName}'. Details: {ex.Message}.", ex);
        }
    }

    private static IQueryable ApplyCollectionClause(
        IQueryable set,
        DynamicFilterClause clause,
        EntityCollectionRegistration collection)
    {
        var operation = clause.Operator?.ToLowerInvariant();
        if (operation == "in" && clause.Values?.Any() == true)
        {
            var values = clause.Values
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .ToArray();
            return set.Where(
                CollectionSearchPredicate(collection, 0, 1, "in"),
                collection.DiscriminatorValue,
                values);
        }

        if (operation is not ("eq" or "contains"))
            throw CreateValidationException(
                $"Unsupported operator '{clause.Operator}' for collection field '{collection.FieldName}'. " +
                "Supported operators: eq, contains, in.");

        var value = clause.Value ?? string.Empty;
        if (operation == "eq" && value.Contains('%'))
        {
            operation = "contains";
            value = value.Replace("%", string.Empty);
        }

        return set.Where(
            CollectionSearchPredicate(collection, 0, 1, operation),
            collection.DiscriminatorValue,
            value);
    }

    private static string CollectionSearchPredicate(
        EntityCollectionRegistration collection,
        int discriminatorArgument,
        int valueArgument,
        string operation)
    {
        var valuePredicate = operation switch
        {
            "contains" =>
                $"({collection.ValueColumn} != null && {collection.ValueColumn}.Contains(@{valueArgument})) || " +
                $"({collection.NormalizedValueColumn} != null && {collection.NormalizedValueColumn}.Contains(@{valueArgument})) || " +
                $"({collection.LabelColumn} != null && {collection.LabelColumn}.Contains(@{valueArgument}))",
            "eq" =>
                $"{collection.ValueColumn} == @{valueArgument} || " +
                $"{collection.NormalizedValueColumn} == @{valueArgument} || " +
                $"{collection.LabelColumn} == @{valueArgument}",
            "in" =>
                $"@{valueArgument}.Contains({collection.ValueColumn}) || " +
                $"@{valueArgument}.Contains({collection.NormalizedValueColumn}) || " +
                $"@{valueArgument}.Contains({collection.LabelColumn})",
            _ => throw CreateValidationException($"Unsupported collection operation '{operation}'.")
        };

        return
            $"{collection.NavigationProperty}.Any(" +
            $"{collection.ActiveColumn} && " +
            $"{collection.DiscriminatorColumn} == @{discriminatorArgument} && ({valuePredicate}))";
    }

    private static (List<DynamicFilterClause> Clauses, string RemainingFilterText) ExtractFieldSpecificFilterClauses(
        string filter,
        List<EntityFieldDto> accessibleFields)
    {
        if (string.IsNullOrWhiteSpace(filter))
            return (new List<DynamicFilterClause>(), string.Empty);

        var filterableByName = accessibleFields
            .Where(field => field.IsFilterable)
            .ToDictionary(field => field.Name, StringComparer.OrdinalIgnoreCase);

        var clauses = new List<DynamicFilterClause>();
        var remaining = _fieldSearchTokenRegex.Replace(filter, match =>
        {
            var fieldName = match.Groups["field"].Value;
            if (!filterableByName.TryGetValue(fieldName, out var fieldMeta))
                return match.Value;

            var value = match.Groups["quoted"].Success
                ? UnquoteFieldTokenValue(match.Groups["quoted"].Value)
                : match.Groups["value"].Value;

            if (string.IsNullOrWhiteSpace(value))
                return " ";

            clauses.Add(new DynamicFilterClause
            {
                Field = fieldMeta.Name,
                Operator = "eq",
                Value = value,
            });

            return " ";
        });

        remaining = string.Join(" ", remaining
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));

        return (clauses, remaining);
    }

    private static string UnquoteFieldTokenValue(string tokenValue)
    {
        if (string.IsNullOrWhiteSpace(tokenValue) || tokenValue.Length < 2)
            return tokenValue;

        var quote = tokenValue[0];
        if ((quote != '\'' && quote != '"') || tokenValue[^1] != quote)
            return tokenValue;

        var inner = tokenValue[1..^1];
        return inner
            .Replace($"\\{quote}", quote.ToString(), StringComparison.Ordinal)
            .Replace("\\\\", "\\", StringComparison.Ordinal);
    }

    private static IQueryable ApplyClause(
        IQueryable set,
        string columnName,
        DynamicFilterClause clause,
        EntityFieldDto fieldMeta)
    {
        return clause.Operator?.ToLowerInvariant() switch
        {
            "eq" => ApplyEqualsClause(set, columnName, clause, fieldMeta),
            "contains" => set.Where($"{columnName}.Contains(@0)", clause.Value ?? ""),
            "gt" => set.Where($"{columnName} > @0", ConvertValue(clause.Value, fieldMeta.DataType)),
            "lt" => set.Where($"{columnName} < @0", ConvertValue(clause.Value, fieldMeta.DataType)),
            "in" when clause.Values?.Any() == true =>
                set.Where($"@0.Contains({columnName})",
                    clause.Values.Select(v => ConvertValue(v, fieldMeta.DataType)).ToArray()),
            _ => throw CreateValidationException($"Unsupported operator '{clause.Operator}'. Supported operators: eq, contains, gt, lt, in.")
        };
    }

    private static IQueryable ApplyEqualsClause(
        IQueryable set,
        string columnName,
        DynamicFilterClause clause,
        EntityFieldDto fieldMeta)
    {
        var value = clause.Value;

        if (string.Equals(fieldMeta.DataType, "datetime", StringComparison.OrdinalIgnoreCase)
            && TryGetRelativeDateRange(value, out var rangeStart, out var rangeEndExclusive))
        {
            return set.Where($"{columnName} >= @0 && {columnName} < @1", rangeStart, rangeEndExclusive);
        }

        if (string.Equals(fieldMeta.DataType, "string", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrEmpty(value)
            && value.Contains('%'))
        {
            // Treat wildcarded eq filters as LIKE/contains behavior.
            var wildcardValue = value.Replace("%", string.Empty);
            return set.Where($"{columnName} != null && {columnName}.Contains(@0)", wildcardValue);
        }

        return set.Where($"{columnName} == @0", ConvertValue(value, fieldMeta.DataType));
    }

    private static AbpValidationException CreateValidationException(string message, Exception innerException = null)
    {
        if (innerException != null)
        {
            message = $"{message} Inner: {innerException.Message}";
        }

        var validationErrors = new List<ValidationResult>
        {
            new(message, new[] { "dynamicQuery" })
        };

        return new AbpValidationException("Method arguments are not valid! See ValidationErrors for details.", validationErrors);
    }

    private static object ConvertValue(string value, string dataType)
    {
        if (value == null) return null;

        return dataType switch
        {
            "boolean" => bool.Parse(value),
            "number" => decimal.Parse(value),
            "datetime" => ConvertDateTimeValue(value),
            "guid" => Guid.Parse(value),
            _ => (object)value
        };
    }

    private static DateTime ConvertDateTimeValue(string value)
    {
        if (TryGetRelativeDateRange(value, out var rangeStart, out _))
            return rangeStart;

        return DateTime.Parse(value);
    }

    private static bool TryGetRelativeDateRange(string value, out DateTime start, out DateTime endExclusive)
    {
        start = default;
        endExclusive = default;

        if (string.IsNullOrWhiteSpace(value))
            return false;

        var normalized = NormalizeRelativeDateKeyword(value);
        var today = DateTime.Today;

        if (TryGetNumberedRelativeDateRange(normalized, today, out start, out endExclusive))
            return true;

        switch (normalized)
        {
            case "today":
                start = today;
                endExclusive = today.AddDays(1);
                return true;
            case "yesterday":
                start = today.AddDays(-1);
                endExclusive = today;
                return true;
            case "tomorrow":
                start = today.AddDays(1);
                endExclusive = today.AddDays(2);
                return true;
            case "this week":
                var dayOfWeek = (int)today.DayOfWeek;
                var daysFromMonday = dayOfWeek == 0 ? 6 : dayOfWeek - 1;
                start = today.AddDays(-daysFromMonday);
                endExclusive = start.AddDays(7);
                return true;
            case "last week":
                dayOfWeek = (int)today.DayOfWeek;
                daysFromMonday = dayOfWeek == 0 ? 6 : dayOfWeek - 1;
                endExclusive = today.AddDays(-daysFromMonday);
                start = endExclusive.AddDays(-7);
                return true;
            case "next week":
                dayOfWeek = (int)today.DayOfWeek;
                daysFromMonday = dayOfWeek == 0 ? 6 : dayOfWeek - 1;
                start = today.AddDays(-daysFromMonday).AddDays(7);
                endExclusive = start.AddDays(7);
                return true;
            case "this month":
                start = new DateTime(today.Year, today.Month, 1);
                endExclusive = start.AddMonths(1);
                return true;
            case "this year":
                start = new DateTime(today.Year, 1, 1);
                endExclusive = start.AddYears(1);
                return true;
            case "last month":
                endExclusive = new DateTime(today.Year, today.Month, 1);
                start = endExclusive.AddMonths(-1);
                return true;
            case "next month":
                start = new DateTime(today.Year, today.Month, 1).AddMonths(1);
                endExclusive = start.AddMonths(1);
                return true;
            case "last year":
                endExclusive = new DateTime(today.Year, 1, 1);
                start = endExclusive.AddYears(-1);
                return true;
            case "next year":
                start = new DateTime(today.Year + 1, 1, 1);
                endExclusive = start.AddYears(1);
                return true;
            case "this quarter":
                start = GetQuarterStart(today);
                endExclusive = start.AddMonths(3);
                return true;
            case "last quarter":
                endExclusive = GetQuarterStart(today);
                start = endExclusive.AddMonths(-3);
                return true;
            case "next quarter":
                start = GetQuarterStart(today).AddMonths(3);
                endExclusive = start.AddMonths(3);
                return true;
            default:
                return false;
        }
    }

    private static bool TryGetNumberedRelativeDateRange(
        string normalized,
        DateTime today,
        out DateTime start,
        out DateTime endExclusive)
    {
        start = default;
        endExclusive = default;

        if (TryParseNumberedKeyword(normalized, "last n days:", out var days))
        {
            start = today.AddDays(-days);
            endExclusive = today.AddDays(1);
            return true;
        }

        if (TryParseNumberedKeyword(normalized, "next n days:", out days))
        {
            start = today;
            endExclusive = today.AddDays(days + 1);
            return true;
        }

        if (TryParseNumberedKeyword(normalized, "n days ago:", out days))
        {
            start = today.AddDays(-days);
            endExclusive = start.AddDays(1);
            return true;
        }

        return false;
    }

    private static bool TryParseNumberedKeyword(string normalized, string prefix, out int number)
    {
        number = 0;

        if (!normalized.StartsWith(prefix, StringComparison.Ordinal))
            return false;

        var suffix = normalized[prefix.Length..].Trim();
        return int.TryParse(suffix, out number) && number >= 0;
    }

    private static DateTime GetQuarterStart(DateTime date)
    {
        var quarterStartMonth = ((date.Month - 1) / 3) * 3 + 1;
        return new DateTime(date.Year, quarterStartMonth, 1);
    }

    private static string NormalizeRelativeDateKeyword(string value)
    {
        return value.Trim()
            .Replace("_", " ", StringComparison.Ordinal)
            .Replace("-", " ", StringComparison.Ordinal)
            .ToLowerInvariant();
    }

    // Phase 2: Dapper SELECT with explicit column list. Field names are from the
    // registry allowlist so they are safe to interpolate as column identifiers.
    // Values are never interpolated — only column names from the allowlist are.
    private static async Task<List<Dictionary<string, object>>> ProjectFieldsAsync(
        vectorappDbContext dbContext,
        string entityName,
        List<string> fieldNames,
        List<Guid> ids,
        int? tenantId,
        Action<string> logDebug = null)
    {
        if (!_tableNames.TryGetValue(entityName, out var tableName))
            throw new InvalidOperationException($"Table name not configured for '{entityName}'.");

        // Id is always projected internally so rows can be ordered and enriched.
        var projectionFields = fieldNames
            .Concat(new[] { "id" })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var columns = string.Join(", ", projectionFields.Select(f => $"[{ToColumnName(f)}]"));

        // Safe: tableName comes from our static dictionary, fieldNames are registry-validated
        var sql = $"SELECT {columns} FROM [{tableName}] WHERE [Id] IN @ids AND [IsDeleted] = 0";
        if (tenantId.HasValue)
            sql += " AND [TenantId] = @tenantId";

        logDebug?.Invoke($"DynamicQuery projection SQL ({entityName}): {sql}; ids={ids.Count}; tenantId={(tenantId.HasValue ? tenantId.Value.ToString() : "null")}");

        var connection = dbContext.Database.GetDbConnection();
        var dbTransaction = dbContext.Database.CurrentTransaction?.GetDbTransaction();
        var wasOpen = connection.State == ConnectionState.Open;

        if (!wasOpen)
            await connection.OpenAsync();

        try
        {
            var rows = await connection.QueryAsync(sql, new { ids, tenantId }, transaction: dbTransaction);

            var projected = rows.Select(row =>
            {
                var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                foreach (var pair in (IDictionary<string, object>)row)
                    dict[ToLowerFirst(pair.Key)] = pair.Value;
                return dict;
            }).ToList();

            var rowsById = projected.ToDictionary(
                row => (Guid)row["id"],
                row => row);
            return ids
                .Where(rowsById.ContainsKey)
                .Select(id => rowsById[id])
                .ToList();
        }
        finally
        {
            if (!wasOpen)
                await connection.CloseAsync();
        }
    }

    private static async Task AttachCollectionFieldsAsync(
        vectorappDbContext dbContext,
        List<Dictionary<string, object>> items,
        List<EntityCollectionRegistration> collections,
        List<Guid> ids)
    {
        var itemsById = items.ToDictionary(item => (Guid)item["id"]);
        var connection = dbContext.Database.GetDbConnection();
        var dbTransaction = dbContext.Database.CurrentTransaction?.GetDbTransaction();
        var wasOpen = connection.State == ConnectionState.Open;

        if (!wasOpen)
            await connection.OpenAsync();

        try
        {
            foreach (var collection in collections)
            {
                var sql =
                    $"SELECT [Id], [{collection.ForeignKeyColumn}] AS [ParentId], " +
                    $"[{collection.LabelColumn}] AS [Label], [{collection.ValueColumn}] AS [Value], " +
                    $"[{collection.PrimaryColumn}] AS [IsPrimary] " +
                    $"FROM [{collection.TableName}] " +
                    $"WHERE [{collection.ForeignKeyColumn}] IN @ids " +
                    $"AND [{collection.DiscriminatorColumn}] = @discriminator " +
                    $"AND [{collection.ActiveColumn}] = 1 AND [IsDeleted] = 0 " +
                    $"ORDER BY [{collection.PrimaryColumn}] DESC, [{collection.LabelColumn}], [{collection.ValueColumn}]";

                var relatedRows = await connection.QueryAsync(
                    sql,
                    new { ids, discriminator = collection.DiscriminatorValue },
                    transaction: dbTransaction);

                var valuesByParent = relatedRows
                    .Cast<IDictionary<string, object>>()
                    .GroupBy(row => (Guid)row["ParentId"])
                    .ToDictionary(
                        group => group.Key,
                        group => group.Select(row => new Dictionary<string, object>
                        {
                            ["id"] = row["Id"],
                            ["label"] = row["Label"],
                            ["value"] = row["Value"],
                            ["isPrimary"] = row["IsPrimary"],
                        }).ToList());

                foreach (var id in ids)
                {
                    if (itemsById.TryGetValue(id, out var item))
                    {
                        item[collection.FieldName] = valuesByParent.TryGetValue(id, out var values)
                            ? values
                            : new List<Dictionary<string, object>>();
                    }
                }
            }
        }
        finally
        {
            if (!wasOpen)
                await connection.CloseAsync();
        }
    }

    private static string ToLowerFirst(string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        if (char.IsLower(value[0]))
            return value;

        return char.ToLowerInvariant(value[0]) + value[1..];
    }
}
