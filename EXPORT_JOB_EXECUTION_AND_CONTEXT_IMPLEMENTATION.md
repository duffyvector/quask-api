# ExportJob Query Execution with Context Integration Guide

## Overview

This guide shows how to integrate the new date range and context array features into your `ExportJobsAppService` or export job execution logic.

## Sample Implementation

### 1. Execute ExportJob Query with Context Substitution

```csharp
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Domain.Repositories;
using Abp.UI;
using vectorapp.Configuration;
using vectorapp.Configuration.Helpers;

namespace vectorapp.Configuration;

public class ExportJobExecutionService : ApplicationService
{
    private readonly IRepository<ExportJob, Guid> _exportJobRepository;
    private readonly IRepository<Connection, Guid> _connectionRepository;
    private readonly IRepository<Dataset, Guid> _datasetRepository;

    public ExportJobExecutionService(
        IRepository<ExportJob, Guid> exportJobRepository,
        IRepository<Connection, Guid> connectionRepository,
        IRepository<Dataset, Guid> datasetRepository)
    {
        _exportJobRepository = exportJobRepository;
        _connectionRepository = connectionRepository;
        _datasetRepository = datasetRepository;
    }

    /// <summary>
    /// Executes an ExportJob, applying date range and context array filters
    /// </summary>
    public async Task<byte[]> ExecuteExportJobAsync(Guid exportJobId)
    {
        // Get export job
        var exportJob = await _exportJobRepository.FirstOrDefaultAsync(x => x.Id == exportJobId);
        if (exportJob == null)
        {
            throw new UserFriendlyException("ExportJob not found");
        }

        // Build combined context
        var contextDict = ExportJobContextHelper.BuildCombinedContext(
            exportJob.StartDate,
            exportJob.EndDate,
            exportJob.ContextArray
        );

        Logger.Info($"Executing ExportJob: {exportJob.Name}");
        Logger.Info($"Context parameters: {contextDict.Count} items");

        if (exportJob.StartDate.HasValue || exportJob.EndDate.HasValue)
        {
            Logger.Info($"Date range: {exportJob.StartDate?.ToShortDateString() ?? "N/A"} to {exportJob.EndDate?.ToShortDateString() ?? "N/A"}");
        }

        // Merge context into query
        var mergedQuery = ExportJobContextHelper.MergeContextIntoQuery(
            exportJob.Query,
            contextDict
        );

        Logger.Info("Merged query template with context variables");

        // Execute query
        var connection = await _connectionRepository.FirstOrDefaultAsync(x => x.Id == exportJob.ImportConnectionId);
        if (connection == null)
        {
            throw new UserFriendlyException("Import connection not found");
        }

        var csvData = await ExecuteQueryToCsvAsync(connection, mergedQuery);

        // If export dataset is defined, generate report
        if (exportJob.ExportDatasetId.HasValue)
        {
            Logger.Info("Generating report using ExportDataset");
            csvData = await GenerateReportAsync(exportJob, csvData, contextDict);
        }

        return csvData;
    }

    /// <summary>
    /// Executes a query against a connection and returns CSV data
    /// </summary>
    private async Task<byte[]> ExecuteQueryToCsvAsync(Connection connection, string query)
    {
        // TODO: Implement based on your data access layer
        // This should execute the query against the connection and return CSV bytes
        throw new NotImplementedException();
    }

    /// <summary>
    /// Generates a report using the ExportDataset and context
    /// </summary>
    private async Task<byte[]> GenerateReportAsync(
        ExportJob exportJob,
        byte[] csvData,
        Dictionary<string, string> contextDict)
    {
        var dataset = await _datasetRepository.FirstOrDefaultAsync(x => x.Id == exportJob.ExportDatasetId);
        if (dataset == null)
        {
            throw new UserFriendlyException("ExportDataset not found");
        }

        // TODO: Use ReportAgentExecutor or similar service
        // return await _reportAgentExecutor.GenerateReportAsync(
        //     dataset,
        //     csvData,
        //     contextDict
        // );

        throw new NotImplementedException();
    }
}
```

### 2. Query Template Examples

#### Example 1: Sales Report with Region and Date Range
```sql
SELECT 
    OrderDate,
    Region,
    SalesAmount,
    Quantity
FROM Orders
WHERE Region = '{{Region}}'
  AND OrderDate >= '{{StartDate}}'
  AND OrderDate <= '{{EndDate}}'
ORDER BY OrderDate DESC
```

**Context Array:**
```json
{
  "Region": "North America"
}
```

**Export Job Configuration:**
- StartDate: 2024-01-01
- EndDate: 2024-12-31
- ContextArray: `{"Region": "North America"}`

**Merged Query Result:**
```sql
SELECT 
    OrderDate,
    Region,
    SalesAmount,
    Quantity
FROM Orders
WHERE Region = 'North America'
  AND OrderDate >= '2024-01-01'
  AND OrderDate <= '2024-12-31'
ORDER BY OrderDate DESC
```

#### Example 2: Multi-Store Inventory Report
```sql
SELECT 
    StoreID,
    ProductID,
    ProductName,
    InventoryCount,
    LastAuditDate
FROM Inventory
WHERE StoreID IN ({{StoreList}})
  AND LastAuditDate >= '{{StartDate}}'
  AND Category = '{{Category}}'
ORDER BY StoreID, ProductName
```

**Context Array:**
```json
{
  "StoreList": "'001','002','003'",
  "Category": "Electronics"
}
```

#### Example 3: Year-to-Date with Multiple Filters
```sql
SELECT 
    Department,
    Employee,
    SalesAmount,
    CommissionRate,
    CalculatedCommission = SalesAmount * CommissionRate
FROM Sales
WHERE Department = '{{Department}}'
  AND SalesDate >= '{{StartDate}}'
  AND SalesDate <= '{{EndDate}}'
  AND EmployeeStatus = '{{EmployeeStatus}}'
  AND SalesAmount > CAST({{MinSalesAmount}} AS DECIMAL)
```

**Context Array:**
```json
{
  "Department": "Enterprise Sales",
  "EmployeeStatus": "Active",
  "MinSalesAmount": "5000"
}
```

**Export Job Configuration:**
- StartDate: 2024-01-01 (Current year start)
- EndDate: TODAY
- ContextArray: `{"Department": "Enterprise Sales", "EmployeeStatus": "Active", "MinSalesAmount": "5000"}`

### 3. Validation Helper

```csharp
public static class ExportJobValidationHelper
{
    /// <summary>
    /// Validates an ExportJob before execution
    /// </summary>
    public static void ValidateExportJob(ExportJob exportJob)
    {
        if (exportJob == null)
        {
            throw new UserFriendlyException("ExportJob cannot be null");
        }

        if (string.IsNullOrWhiteSpace(exportJob.Query))
        {
            throw new UserFriendlyException("ExportJob must have a Query");
        }

        // Validate date range if both dates provided
        if (exportJob.StartDate.HasValue && exportJob.EndDate.HasValue)
        {
            if (exportJob.StartDate > exportJob.EndDate)
            {
                throw new UserFriendlyException(
                    $"StartDate ({exportJob.StartDate:yyyy-MM-dd}) cannot be after EndDate ({exportJob.EndDate:yyyy-MM-dd})");
            }
        }

        // Validate context array format
        if (!string.IsNullOrWhiteSpace(exportJob.ContextArray))
        {
            if (!ExportJobContextHelper.IsValidContextArray(exportJob.ContextArray))
            {
                throw new UserFriendlyException("ContextArray contains invalid JSON format");
            }
        }

        // Validate query has valid substitution syntax
        ValidateQuerySyntax(exportJob.Query);
    }

    /// <summary>
    /// Validates that query uses correct placeholder syntax
    /// </summary>
    private static void ValidateQuerySyntax(string query)
    {
        if (query.Contains("{{") && !query.Contains("}}"))
        {
            throw new UserFriendlyException("Query has unclosed placeholder: {{ without matching }}");
        }

        if (query.Contains("}}") && !query.Contains("{{"))
        {
            throw new UserFriendlyException("Query has unmatched placeholder: }} without opening {{");
        }
    }

    /// <summary>
    /// Gets list of all placeholder variables in a query
    /// </summary>
    public static List<string> ExtractQueryVariables(string query)
    {
        var variables = new List<string>();
        var pattern = new System.Text.RegularExpressions.Regex(@"\{\{(\s*\w+\s*)\}\}");
        var matches = pattern.Matches(query);

        foreach (System.Text.RegularExpressions.Match match in matches)
        {
            var varName = match.Groups[1].Value.Trim();
            if (!variables.Contains(varName))
            {
                variables.Add(varName);
            }
        }

        return variables;
    }

    /// <summary>
    /// Validates that all required query variables are provided in context
    /// </summary>
    public static void ValidateContextCompleteness(string query, Dictionary<string, string> contextDict)
    {
        var requiredVars = ExtractQueryVariables(query);
        var providedVars = new HashSet<string>(contextDict.Keys);

        // These are automatically provided
        providedVars.Add("StartDate");
        providedVars.Add("StartDateFull");
        providedVars.Add("EndDate");
        providedVars.Add("EndDateFull");

        var missingVars = new List<string>();
        foreach (var requiredVar in requiredVars)
        {
            if (!providedVars.Contains(requiredVar))
            {
                missingVars.Add(requiredVar);
            }
        }

        if (missingVars.Count > 0)
        {
            throw new UserFriendlyException(
                $"Query references variables that are not in context: {string.Join(", ", missingVars)}");
        }
    }
}
```

### 4. Usage in AppService

```csharp
public class ExportJobsAppService : CrudAppService<ExportJob, ExportJobDto, Guid, GetExportJobsInput, CreateOrEditExportJobDto>
{
    private readonly ExportJobExecutionService _executionService;

    public ExportJobsAppService(
        IRepository<ExportJob, Guid> repository,
        ExportJobExecutionService executionService)
        : base(repository)
    {
        _executionService = executionService;
    }

    /// <summary>
    /// Creates or edits an ExportJob with validation
    /// </summary>
    public override async Task<ExportJobDto> CreateOrEditAsync(CreateOrEditExportJobDto input)
    {
        // Map DTO to entity
        ExportJob entity;
        if (input.Id.HasValue)
        {
            entity = await Repository.FirstOrDefaultAsync(input.Id.Value);
            if (entity == null)
            {
                throw new UserFriendlyException("ExportJob not found");
            }
            ObjectMapper.Map(input, entity);
        }
        else
        {
            entity = ObjectMapper.Map<ExportJob>(input);
        }

        // Validate before saving
        ExportJobValidationHelper.ValidateExportJob(entity);

        // Validate context completeness
        if (!string.IsNullOrWhiteSpace(entity.Query))
        {
            var contextDict = ExportJobContextHelper.BuildCombinedContext(
                entity.StartDate,
                entity.EndDate,
                entity.ContextArray
            );

            ExportJobValidationHelper.ValidateContextCompleteness(entity.Query, contextDict);
        }

        // Save
        entity = await Repository.InsertOrUpdateAsync(entity);
        await CurrentUnitOfWork.SaveChangesAsync();

        return MapToEntityDto(entity);
    }

    /// <summary>
    /// Executes an ExportJob and returns the result
    /// </summary>
    [AbpAuthorize(PermissionNames.Pages_ExportJobs_Execute)]
    public async Task<ExecuteExportJobResultDto> ExecuteAsync(Guid id)
    {
        var result = new ExecuteExportJobResultDto();

        try
        {
            var csvData = await _executionService.ExecuteExportJobAsync(id);
            result.Success = true;
            result.Message = "ExportJob executed successfully";
            result.DataSize = csvData.Length;
            result.ExecutedAt = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            Logger.Error($"ExportJob execution failed: {ex.Message}", ex);
            result.Success = false;
            result.Message = ex is UserFriendlyException ? ex.Message : "An error occurred during execution";
            result.ErrorDetails = ex.Message;
        }

        return result;
    }
}

public class ExecuteExportJobResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; }
    public long DataSize { get; set; }
    public DateTime ExecutedAt { get; set; }
    public string ErrorDetails { get; set; }
}
```

## Testing Examples

```csharp
[TestClass]
public class ExportJobContextHelperTests
{
    [TestMethod]
    public void ParseContextArray_ValidJson_ReturnsCorrectDictionary()
    {
        var json = @"{""Region"":""North America"",""Store"":""001""}";
        var result = ExportJobContextHelper.ParseContextArray(json);

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("North America", result["Region"]);
        Assert.AreEqual("001", result["Store"]);
    }

    [TestMethod]
    public void MergeContextIntoQuery_WithPlaceholders_ReplacesCorrectly()
    {
        var query = "SELECT * FROM Sales WHERE Region = {{Region}} AND StartDate >= '{{StartDate}}'";
        var context = new Dictionary<string, string>
        {
            { "Region", "North America" },
            { "StartDate", "2024-01-01" }
        };

        var result = ExportJobContextHelper.MergeContextIntoQuery(query, context);

        Assert.AreEqual(
            "SELECT * FROM Sales WHERE Region = North America AND StartDate >= '2024-01-01'",
            result);
    }

    [TestMethod]
    public void BuildCombinedContext_WithDatesAndArray_IncludesAllVariables()
    {
        var combined = ExportJobContextHelper.BuildCombinedContext(
            new DateTime(2024, 1, 1),
            new DateTime(2024, 12, 31),
            @"{""Region"":""North America""}"
        );

        Assert.AreEqual("2024-01-01", combined["StartDate"]);
        Assert.AreEqual("2024-12-31", combined["EndDate"]);
        Assert.AreEqual("North America", combined["Region"]);
    }

    [TestMethod]
    public void IsValidContextArray_InvalidJson_ReturnsFalse()
    {
        var invalidJson = @"{""Region"":""North America"" INVALID}";
        var result = ExportJobContextHelper.IsValidContextArray(invalidJson);

        Assert.IsFalse(result);
    }
}
```

## Best Practices

1. **Always validate context** before executing queries
2. **Use specific date formats** (ISO 8601: yyyy-MM-dd)
3. **Document required variables** in query templates
4. **Test with sample data** before scheduling
5. **Monitor execution logs** for context substitution details
6. **Validate SQL injection risks** in context values
7. **Keep context array under 10,000 characters** (enforced by schema)
8. **Use meaningful variable names** in templates
9. **Provide default values** where context is optional
10. **Version your queries** if they change frequently
