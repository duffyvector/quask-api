# ExportJob Date Range and Context Array Implementation

## Overview

The `ExportJob` entity has been enhanced to support dynamic date-based queries and flexible context parameters. This allows reports to be filtered by date ranges and customized with additional contextual data.

## New Features

### 1. **Start Date and End Date**
- **Property**: `DateTime? StartDate` and `DateTime? EndDate`
- **Purpose**: Define the query date range (e.g., last month, year-to-date)
- **Use Cases**:
  - Sales reports for specific date ranges
  - Monthly data exports
  - Year-to-date analysis
  - Custom period queries

### 2. **Context Array**
- **Property**: `string ContextArray` (JSON string, max 10,000 characters)
- **Purpose**: Store flexible key-value parameters for query customization
- **Format**: JSON dictionary
- **Use Cases**:
  - Regional/store filtering
  - Product category selection
  - Department/business unit parameters
  - Any dynamic query parameter

## Database Schema

```sql
ALTER TABLE ExportJobs
ADD 
    StartDate DATETIME2 NULL,
    EndDate DATETIME2 NULL,
    ContextArray NVARCHAR(10000) NULL;
```

## DTOs

All DTOs have been updated to include the new properties:

### ExportJobDto
```csharp
public class ExportJobDto : EntityDto<Guid>
{
    public string Name { get; set; }
    public string Query { get; set; }
    public string QueryParams { get; set; }
    public string Schedule { get; set; }
    public Guid? ImportConnectionId { get; set; }
    public Guid? ExportConnectionId { get; set; }
    public Guid? ExportDatasetId { get; set; }
    
    // NEW PROPERTIES
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string ContextArray { get; set; }  // JSON string
}
```

### CreateOrEditExportJobDto
```csharp
public class CreateOrEditExportJobDto : EntityDto<Guid?>
{
    // ... existing properties ...
    
    // NEW PROPERTIES
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    
    [StringLength(ExportJobConsts.MaxContextArrayLength)]
    public string ContextArray { get; set; }  // JSON string
}
```

## Helper Class: ExportJobContextHelper

A utility class has been created to manage context operations: `ExportJobContextHelper`

### Key Methods

#### Parse Context Array
```csharp
// Convert JSON string to Dictionary
var contextDict = ExportJobContextHelper.ParseContextArray(exportJob.ContextArray);
// Result: { "Region": "North America", "Store": "001" }
```

#### Serialize Context Array
```csharp
// Convert Dictionary to JSON string
var json = ExportJobContextHelper.SerializeContextArray(contextDict);
// Result: "{\"Region\":\"North America\",\"Store\":\"001\"}"
```

#### Merge Context Into Query
```csharp
// Replace {{variable}} placeholders in query
var query = "SELECT * FROM Sales WHERE Region = {{Region}} AND StartDate >= '{{StartDate}}'";
var contextDict = new Dictionary<string, string>
{
    { "Region", "North America" },
    { "StartDate", "2024-01-01" }
};

var mergedQuery = ExportJobContextHelper.MergeContextIntoQuery(query, contextDict);
// Result: "SELECT * FROM Sales WHERE Region = North America AND StartDate >= '2024-01-01'"
```

#### Build Combined Context
```csharp
// Combines StartDate, EndDate, and ContextArray into single dictionary
var combined = ExportJobContextHelper.BuildCombinedContext(
    startDate: new DateTime(2024, 1, 1),
    endDate: new DateTime(2024, 12, 31),
    contextArrayJson: "{\"Region\":\"North America\"}"
);

// Result includes:
// - StartDate: "2024-01-01"
// - StartDateFull: "2024-01-01 00:00:00"
// - EndDate: "2024-12-31"
// - EndDateFull: "2024-12-31 00:00:00"
// - Region: "North America"
```

## Usage Examples

### Example 1: Create an ExportJob with Date Range and Context

```csharp
var exportJobDto = new CreateOrEditExportJobDto
{
    Name = "Q4 2024 Sales Report",
    Query = @"
        SELECT * FROM Sales 
        WHERE Region = {{Region}}
        AND StartDate >= '{{StartDate}}'
        AND EndDate <= '{{EndDate}}'
    ",
    Schedule = "Monthly",
    ImportConnectionId = Guid.Parse("12345678-1234-1234-1234-123456789012"),
    ExportConnectionId = Guid.Parse("87654321-4321-4321-4321-210987654321"),
    ExportDatasetId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
    
    // NEW: Date range
    StartDate = new DateTime(2024, 10, 1),
    EndDate = new DateTime(2024, 12, 31),
    
    // NEW: Context array
    ContextArray = @"
    {
        ""Region"": ""North America"",
        ""Store"": ""001"",
        ""Department"": ""Sales""
    }"
};

var result = await _exportJobsAppService.CreateOrEditAsync(exportJobDto);
```

### Example 2: Execute ExportJob with Context Substitution

```csharp
public async Task ExecuteExportJobAsync(ExportJob exportJob)
{
    // Build combined context from dates and context array
    var contextDict = ExportJobContextHelper.BuildCombinedContext(
        exportJob.StartDate,
        exportJob.EndDate,
        exportJob.ContextArray
    );

    // Merge context into query
    var mergedQuery = ExportJobContextHelper.MergeContextIntoQuery(
        exportJob.Query,
        contextDict
    );

    // Execute merged query
    var queryResult = await ExecuteQueryAsync(mergedQuery);

    // Use context for report generation if ExportDataset is defined
    if (exportJob.ExportDatasetId.HasValue)
    {
        var dataset = await _datasetRepository.GetAsync(exportJob.ExportDatasetId.Value);
        var report = await _reportAgentExecutor.GenerateReportAsync(
            dataset,
            csvData,
            contextDict  // Pass combined context to report
        );
    }

    return queryResult;
}
```

### Example 3: Display ExportJob with Human-Readable Context

```csharp
public string FormatExportJobDetails(ExportJobDto jobDto)
{
    var sb = new StringBuilder();
    sb.AppendLine($"Job: {jobDto.Name}");
    
    if (jobDto.StartDate.HasValue)
    {
        sb.AppendLine($"Period: {jobDto.StartDate:yyyy-MM-dd} to {jobDto.EndDate:yyyy-MM-dd}");
    }

    var contextDict = ExportJobContextHelper.ParseContextArray(jobDto.ContextArray);
    if (contextDict.Count > 0)
    {
        sb.AppendLine("Context Parameters:");
        foreach (var kvp in contextDict)
        {
            sb.AppendLine($"  - {kvp.Key}: {kvp.Value}");
        }
    }

    return sb.ToString();
}
```

### Example 4: Validate Context Before Saving

```csharp
public async Task CreateOrEditExportJobAsync(CreateOrEditExportJobDto dto)
{
    // Validate context array if provided
    if (!string.IsNullOrEmpty(dto.ContextArray))
    {
        if (!ExportJobContextHelper.IsValidContextArray(dto.ContextArray))
        {
            throw new UserFriendlyException("ContextArray contains invalid JSON");
        }
    }

    // Validate date range
    if (dto.StartDate.HasValue && dto.EndDate.HasValue)
    {
        if (dto.StartDate > dto.EndDate)
        {
            throw new UserFriendlyException("StartDate cannot be after EndDate");
        }
    }

    // Proceed with creation
    await _exportJobsAppService.CreateOrEditAsync(dto);
}
```

## Integration with ReportAgentExecutor

The `ReportAgentExecutor.GenerateReportAsync()` already supports context arrays. You can now pass the combined context:

```csharp
public async Task GenerateExportJobReportAsync(ExportJob exportJob, byte[] csvData)
{
    // Build combined context
    var contextDict = ExportJobContextHelper.BuildCombinedContext(
        exportJob.StartDate,
        exportJob.EndDate,
        exportJob.ContextArray
    );

    // Generate report with context
    var htmlReport = await _reportAgentExecutor.GenerateReportAsync(
        dataset: exportJob.ExportDatasetFk,
        csvData: csvData,
        contextArray: contextDict,
        toEmails: new List<string> { "user@example.com" }
    );

    return htmlReport;
}
```

## API Endpoints

When updating the `ExportJobsAppService` REST endpoints, include the new properties:

### POST /api/app/exportJobs/createOrEdit

**Request Body:**
```json
{
  "id": null,
  "name": "Q4 Sales Report",
  "query": "SELECT * FROM Sales WHERE Region = {{Region}} AND Date >= {{StartDate}}",
  "queryParams": null,
  "schedule": "Monthly",
  "importConnectionId": "12345678-1234-1234-1234-123456789012",
  "exportConnectionId": "87654321-4321-4321-4321-210987654321",
  "exportDatasetId": "11111111-1111-1111-1111-111111111111",
  "startDate": "2024-01-01T00:00:00Z",
  "endDate": "2024-12-31T23:59:59Z",
  "contextArray": "{\"Region\":\"North America\",\"Store\":\"001\"}"
}
```

### GET /api/app/exportJobs/get/{id}

**Response:**
```json
{
  "id": "99999999-9999-9999-9999-999999999999",
  "name": "Q4 Sales Report",
  "query": "SELECT * FROM Sales WHERE Region = {{Region}} AND Date >= {{StartDate}}",
  "queryParams": null,
  "schedule": "Monthly",
  "importConnectionId": "12345678-1234-1234-1234-123456789012",
  "exportConnectionId": "87654321-4321-4321-4321-210987654321",
  "exportDatasetId": "11111111-1111-1111-1111-111111111111",
  "startDate": "2024-01-01T00:00:00Z",
  "endDate": "2024-12-31T23:59:59Z",
  "contextArray": "{\"Region\":\"North America\",\"Store\":\"001\"}"
}
```

## Constants

Updated in `ExportJobConsts`:

```csharp
public class ExportJobConsts
{
    public const int MinNameLength = 1;
    public const int MaxNameLength = 100;
    public const int MinScheduleLength = 1;
    public const int MaxScheduleLength = 30;
    public const int MaxContextArrayLength = 10000;  // NEW
}
```

## JSON Context Array Examples

### Sales by Region
```json
{
  "Region": "North America",
  "SalesTeam": "Enterprise",
  "Currency": "USD"
}
```

### Inventory Report
```json
{
  "Warehouse": "Main Distribution Center",
  "Category": "Electronics",
  "IncludeBackorders": "true"
}
```

### Customer Analytics
```json
{
  "Segment": "Premium",
  "Country": "USA",
  "MinOrderValue": "1000"
}
```

## Benefits

1. **Flexibility**: Support any number of query parameters without schema changes
2. **Date-Aware**: Built-in support for date-range queries
3. **Context Passing**: Share parameters across query execution, report generation, and agents
4. **Reusability**: Same ExportJob can be scheduled with different contexts
5. **Version-Safe**: No breaking changes to existing ExportJobs (new properties are optional)

## Migration

A migration has been created: `20260706000000_Added StartDate EndDate ContextArray to ExportJob.cs`

Apply it with:
```powershell
Update-Database -Context vectorappDbContext -Migration "20260706000000_Added StartDate EndDate ContextArray to ExportJob"
```

Or manually run the SQL in the migration file.

## Backward Compatibility

- Existing ExportJobs continue to work (new properties are nullable)
- No data loss on migration
- Queries without placeholders are unaffected
- Optional properties ensure no breaking changes

## Next Steps

1. Update `ExportJobsAppService` to handle new properties (if not auto-mapped)
2. Update UI forms to include Start/End Date and Context Array fields
3. Update query templates to use {{variable}} syntax where needed
4. Test with sample data and actual queries
5. Document context array format for each report type
