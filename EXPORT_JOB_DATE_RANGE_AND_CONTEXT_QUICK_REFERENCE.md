# ExportJob Date Range and Context Array - Quick Reference

## What Changed?

The `ExportJob` entity now supports:
- **StartDate** (DateTime?) - Beginning of date range for queries
- **EndDate** (DateTime?) - End of date range for queries  
- **ContextArray** (string, JSON) - Flexible key-value parameters

## Quick Start

### 1. Create ExportJob with Date Range and Context
```csharp
var dto = new CreateOrEditExportJobDto
{
    Name = "Q4 Sales",
    Query = "SELECT * FROM Sales WHERE Region = {{Region}} AND Date >= '{{StartDate}}'",
    Schedule = "Monthly",
    ImportConnectionId = connId,
    ExportConnectionId = expConnId,
    
    // NEW PROPERTIES
    StartDate = new DateTime(2024, 10, 1),
    EndDate = new DateTime(2024, 12, 31),
    ContextArray = @"{""Region"":""North America""}"
};

await _exportJobsAppService.CreateOrEditAsync(dto);
```

### 2. Parse and Use Context
```csharp
// Parse JSON context to dictionary
var contextDict = ExportJobContextHelper.ParseContextArray(exportJob.ContextArray);

// Build combined context (includes dates + context)
var combined = ExportJobContextHelper.BuildCombinedContext(
    exportJob.StartDate,
    exportJob.EndDate,
    exportJob.ContextArray
);

// Merge into query template
var query = ExportJobContextHelper.MergeContextIntoQuery(exportJob.Query, combined);
```

## Key Helper Methods

| Method | Purpose | Example |
|--------|---------|---------|
| `ParseContextArray(json)` | Convert JSON to Dictionary | `{"Region":"North America"}` ? Dict |
| `SerializeContextArray(dict)` | Convert Dictionary to JSON | Dict ? `{"Region":"North America"}` |
| `MergeContextIntoQuery(query, dict)` | Replace {{var}} in query | `SELECT * WHERE Region={{Region}}` ? Actual value |
| `BuildCombinedContext(start, end, json)` | Combine dates + context | Merges StartDate, EndDate + ContextArray |
| `IsValidContextArray(json)` | Validate JSON format | Returns true/false |
| `GetContextValue(json, key)` | Get single value | Get "Region" from JSON |

## Query Template Syntax

Use `{{variable}}` or `{{ variable }}` placeholders:

```sql
SELECT *
FROM Sales
WHERE Region = {{Region}}
  AND StartDate >= '{{StartDate}}'
  AND EndDate <= '{{EndDate}}'
  AND Store = {{ Store }}
```

## Context Array JSON Format

```json
{
  "Region": "North America",
  "Store": "001",
  "Currency": "USD",
  "Department": "Sales"
}
```

**Constraints:**
- Max 10,000 characters
- Valid JSON format
- String key-value pairs
- No nested objects (keep it flat)

## Database Fields

| Column | Type | Nullable | MaxLength | Notes |
|--------|------|----------|-----------|-------|
| StartDate | datetime2 | Yes | - | Query start date |
| EndDate | datetime2 | Yes | - | Query end date |
| ContextArray | nvarchar | Yes | 10000 | JSON string |

## DTOs Updated

All DTOs include new properties:
- `ExportJobDto`
- `CreateOrEditExportJobDto`

## Common Use Cases

### 1. Monthly Sales Report
```csharp
StartDate = new DateTime(2024, 1, 1)
EndDate = new DateTime(2024, 1, 31)
ContextArray = "{\"Region\":\"North America\"}"
```

### 2. Year-to-Date Analysis
```csharp
StartDate = new DateTime(DateTime.Now.Year, 1, 1)
EndDate = DateTime.Now
ContextArray = "{\"Department\":\"Finance\",\"Status\":\"Approved\"}"
```

### 3. Custom Period with Multiple Filters
```csharp
StartDate = new DateTime(2023, 4, 1)
EndDate = new DateTime(2023, 6, 30)
ContextArray = "{\"Store\":\"001\",\"Category\":\"Electronics\",\"MinPrice\":\"100\"}"
```

## Validation

Before execution, validate:

```csharp
// Check dates
if (exportJob.StartDate > exportJob.EndDate)
    throw new UserFriendlyException("StartDate must be before EndDate");

// Check JSON
if (!ExportJobContextHelper.IsValidContextArray(exportJob.ContextArray))
    throw new UserFriendlyException("Invalid JSON in ContextArray");

// Check query has all required variables
var required = ExtractQueryVariables(exportJob.Query);
var available = BuildCombinedContext(...).Keys;
// Verify all required are available
```

## Example: Complete Flow

```csharp
// 1. Create with context
var exportJob = new CreateOrEditExportJobDto
{
    Name = "Q4 Report",
    Query = "SELECT * FROM Orders WHERE Region={{Region}} AND OrderDate>='{{StartDate}}'",
    StartDate = new DateTime(2024, 10, 1),
    EndDate = new DateTime(2024, 12, 31),
    ContextArray = "{\"Region\":\"EMEA\"}"
};

// 2. Build context
var context = ExportJobContextHelper.BuildCombinedContext(
    exportJob.StartDate,
    exportJob.EndDate,
    exportJob.ContextArray
);
// Result: {StartDate: "2024-10-01", EndDate: "2024-12-31", Region: "EMEA"}

// 3. Merge query
var mergedQuery = ExportJobContextHelper.MergeContextIntoQuery(
    exportJob.Query,
    context
);
// Result: "SELECT * FROM Orders WHERE Region=EMEA AND OrderDate>='2024-10-01'"

// 4. Execute query and generate report
var data = ExecuteQuery(mergedQuery);
var report = GenerateReport(data, context);
```

## Files Added/Modified

| File | Type | Change |
|------|------|--------|
| `ExportJob.cs` | Entity | Added StartDate, EndDate, ContextArray |
| `ExportJobDto.cs` | DTO | Added StartDate, EndDate, ContextArray |
| `CreateOrEditExportJobDto.cs` | DTO | Added StartDate, EndDate, ContextArray |
| `ExportJobConsts.cs` | Constants | Added MaxContextArrayLength |
| `ExportJobContextHelper.cs` | Helper | NEW - Context utilities |
| Migration file | Database | NEW - Add columns |

## Migration

Run EF Core migration:
```powershell
Update-Database -Context vectorappDbContext
```

Or manually execute SQL from migration file.

## API Endpoint Example

**POST /api/app/exportJobs/createOrEdit**
```json
{
  "name": "Q4 Report",
  "query": "SELECT * FROM Sales WHERE Region={{Region}} AND Date>='{{StartDate}}'",
  "schedule": "Monthly",
  "importConnectionId": "12345678...",
  "startDate": "2024-10-01",
  "endDate": "2024-12-31",
  "contextArray": "{\"Region\":\"APAC\", \"Currency\":\"SGD\"}"
}
```

## Backward Compatibility

? All new properties are optional (nullable)
? Existing ExportJobs work without changes
? No breaking changes
? Zero data loss on migration

## Support Integration

- **ReportAgentExecutor** - Already supports context dictionaries
- **Query Execution** - Use `MergeContextIntoQuery()` helper
- **UI Forms** - Add date pickers and context JSON editor
- **Validation** - Use `ExportJobValidationHelper` class
- **Email Reports** - Context merged into email templates too

## Troubleshooting

| Issue | Solution |
|-------|----------|
| Invalid JSON error | Use JSON validator, check quotes and commas |
| Variable not replaced | Check placeholder syntax {{VarName}} matches context key |
| Query has empty values | Ensure all {{var}} are in context or have defaults |
| Date format wrong | Use ISO 8601: yyyy-MM-dd |
| Context too large | Keep under 10,000 chars, remove unnecessary fields |

## Documentation Files

- `EXPORT_JOB_DATE_RANGE_AND_CONTEXT_GUIDE.md` - Comprehensive guide
- `EXPORT_JOB_EXECUTION_AND_CONTEXT_IMPLEMENTATION.md` - Implementation details
- `EXPORT_JOB_DATE_RANGE_AND_CONTEXT_QUICK_REFERENCE.md` - This file
