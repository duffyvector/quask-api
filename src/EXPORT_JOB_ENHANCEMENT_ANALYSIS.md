# ? ExportJob Enhancement - Export Filename & Export Format Analysis

## Executive Summary

Yes, adding an export filename is a **GREAT idea**. I recommend adding multiple related fields to make the export functionality complete and flexible.

---

## ?? Recommended Fields to Add to ExportJob

### 1. **ExportFilename** (ESSENTIAL)
```csharp
/// <summary>
/// The filename (without extension) for the exported file.
/// Supports dynamic tokens for substitution:
/// - {{Date}} ? Current date (YYYYMMDD format)
/// - {{DateTime}} ? Current date/time (YYYYMMDDHHmmss)
/// - {{JobName}} ? The export job name
/// - {{DateRange}} ? StartDate-EndDate range
/// Example: "Sales_Report_{{Date}}" ? "Sales_Report_20240515.csv"
/// If not set, defaults to job name with timestamp.
/// </summary>
[StringLength(255)]
public virtual string ExportFilename { get; set; }
```

### 2. **ExportFileFormat** (ESSENTIAL)
```csharp
/// <summary>
/// The format to export data in.
/// Supported values: "CSV", "Excel", "JSON", "XML", "Parquet", "SQL"
/// - CSV: Comma-separated values (default, most compatible)
/// - Excel: .xlsx format with formatting
/// - JSON: JSON array format
/// - XML: XML document format
/// - Parquet: Columnar storage format (big data friendly)
/// - SQL: INSERT statements
/// </summary>
[StringLength(20)]
public virtual string ExportFileFormat { get; set; } = "CSV";
```

### 3. **ExportDestination** (CONDITIONAL)
```csharp
/// <summary>
/// Where to export the file. Determines behavior of ExportConnectionId vs ExportDatasetId.
/// Supported values: "Database", "AzureBlob", "FileShare", "Email", "Api"
/// - Database: Insert results into ExportConnectionId target table
/// - AzureBlob: Upload file to Azure Blob Storage
/// - FileShare: Save to network file share or local storage
/// - Email: Send file as attachment via email
/// - Api: POST results to an external API endpoint
/// </summary>
[StringLength(20)]
public virtual string ExportDestination { get; set; } = "Database";
```

### 4. **ExportTableName** (CONDITIONAL)
```csharp
/// <summary>
/// Target table name when ExportDestination is "Database".
/// If null, uses a default naming convention based on job name.
/// Examples: "SalesExports_Monthly", "RegionalReports_Archive"
/// </summary>
[StringLength(255)]
public virtual string ExportTableName { get; set; }
```

### 5. **ExportStoragePath** (CONDITIONAL)
```csharp
/// <summary>
/// Storage path for file-based exports (used with FileShare, AzureBlob, Email destinations).
/// Examples:
/// - FileShare: "\\\\server\\share\\exports\\" or "C:\\Exports\\"
/// - AzureBlob: "container/exports/" (container in Azure Blob Storage)
/// - Email: recipient email address
/// - API: "https://api.example.com/export/import"
/// </summary>
[StringLength(1024)]
public virtual string ExportStoragePath { get; set; }
```

### 6. **IncludeHeaders** (OPTIONAL)
```csharp
/// <summary>
/// Whether to include column headers in the exported file.
/// Default: true for CSV/Excel, false for SQL INSERT statements.
/// </summary>
public virtual bool IncludeHeaders { get; set; } = true;
```

### 7. **IsActive** (OPERATIONAL)
```csharp
/// <summary>
/// Whether this export job is currently active/enabled.
/// Inactive jobs won't execute even if scheduled.
/// </summary>
public virtual bool IsActive { get; set; } = true;
```

---

## ?? Field Summary Table

| Field | Type | Required | Default | Purpose |
|-------|------|----------|---------|---------|
| **ExportFilename** | string(255) | Optional | Job name + timestamp | File naming with token substitution |
| **ExportFileFormat** | string(20) | Optional | "CSV" | Export format (CSV, Excel, JSON, XML, etc.) |
| **ExportDestination** | string(20) | Optional | "Database" | Where to export (DB, Blob, FileShare, Email, API) |
| **ExportTableName** | string(255) | Optional | Auto-generated | Target table for database exports |
| **ExportStoragePath** | string(1024) | Optional | null | Path/endpoint for file-based exports |
| **IncludeHeaders** | bool | Optional | true | Include column headers in export |
| **IsActive** | bool | Optional | true | Enable/disable export job |

---

## ?? Export Flow Logic

```
ExecuteExportJobAsync()
  ?
  ?? Step 1-7: Execute query ? Get ResultData (DataTable)
  ?
  ?? Step 8a: Determine Export Destination
  ?   ?? If ExportDestination == "Database"
  ?       ?? Get ExportTableName (or auto-generate)
  ?       ?? Build INSERT/UPSERT statements
  ?       ?? Execute against ExportConnectionId
  ?       ?? Log: "Exported X rows to table Y"
  ?
  ?? Step 8b: If ExportDestination == "FileShare"
  ?   ?? Build filename with token substitution
  ?   ?? Convert ResultData to requested format (CSV/Excel/JSON)
  ?   ?? Save to ExportStoragePath
  ?   ?? Log: "Exported to file: filename"
  ?
  ?? Step 8c: If ExportDestination == "AzureBlob"
  ?   ?? Build filename with token substitution
  ?   ?? Convert ResultData to format
  ?   ?? Upload to Azure Blob Storage at ExportStoragePath
  ?   ?? Log: "Uploaded to Azure Blob: container/file"
  ?
  ?? Step 8d: If ExportDestination == "Email"
  ?   ?? Build filename
  ?   ?? Convert to format
  ?   ?? Send email with file attachment to ExportStoragePath
  ?   ?? Log: "Email sent to: recipient"
  ?
  ?? Step 8e: If ExportDestination == "API"
      ?? Convert ResultData to JSON
      ?? POST to ExportStoragePath endpoint
      ?? Log: "Posted to API: endpoint"
```

---

## ?? Implementation Example

### Updated ExportJob Entity

```csharp
[Table("ExportJobs")]
public class ExportJob : FullAuditedEntity<Guid>, IMayHaveTenant
{
    // ... existing fields ...
    
    // NEW FIELDS FOR STEP 8
    
    /// <summary>
    /// The filename (without extension) for exported files.
    /// Supports tokens: {{Date}}, {{DateTime}}, {{JobName}}, {{DateRange}}
    /// </summary>
    [StringLength(255)]
    public virtual string ExportFilename { get; set; }

    /// <summary>
    /// Export file format: CSV, Excel, JSON, XML, Parquet, SQL
    /// </summary>
    [StringLength(20)]
    public virtual string ExportFileFormat { get; set; } = "CSV";

    /// <summary>
    /// Export destination: Database, AzureBlob, FileShare, Email, API
    /// </summary>
    [StringLength(20)]
    public virtual string ExportDestination { get; set; } = "Database";

    /// <summary>
    /// Target table name for database exports
    /// </summary>
    [StringLength(255)]
    public virtual string ExportTableName { get; set; }

    /// <summary>
    /// Storage path for file-based exports or API endpoint
    /// </summary>
    [StringLength(1024)]
    public virtual string ExportStoragePath { get; set; }

    /// <summary>
    /// Include column headers in export
    /// </summary>
    public virtual bool IncludeHeaders { get; set; } = true;

    /// <summary>
    /// Whether this export job is currently active
    /// </summary>
    public virtual bool IsActive { get; set; } = true;
}
```

### Updated ExportJobConsts

```csharp
public class ExportJobConsts
{
    public const int MinNameLength = 1;
    public const int MaxNameLength = 100;

    public const int MinScheduleLength = 1;
    public const int MaxScheduleLength = 30;

    public const int MaxContextArrayLength = 10000;

    // NEW CONSTANTS
    public const int MinFilenameLength = 1;
    public const int MaxFilenameLength = 255;

    public const int MinFormatLength = 1;
    public const int MaxFormatLength = 20;

    public const int MinDestinationLength = 1;
    public const int MaxDestinationLength = 20;

    public const int MinTableNameLength = 1;
    public const int MaxTableNameLength = 255;

    public const int MinStoragePathLength = 1;
    public const int MaxStoragePathLength = 1024;
}
```

### Implementation in ExportJobsAppService

```csharp
// TODO: Step 8: Export results based on ExportDestination
if (!exportJob.IsActive)
{
    Logger.Info("Export job is inactive, skipping export.");
    return;
}

Logger.Info($"Export Destination: {exportJob.ExportDestination}");
Logger.Info($"Export Format: {exportJob.ExportFileFormat}");

try
{
    switch (exportJob.ExportDestination?.ToLowerInvariant())
    {
        case "database":
            await ExportToConnectionAsync(exportJob, resultData);
            break;

        case "azureblob":
            await ExportToAzureBlobAsync(exportJob, resultData);
            break;

        case "fileshare":
            await ExportToFileShareAsync(exportJob, resultData);
            break;

        case "email":
            await ExportViaEmailAsync(exportJob, resultData);
            break;

        case "api":
            await ExportToApiAsync(exportJob, resultData);
            break;

        default:
            Logger.Warn($"Unknown export destination: {exportJob.ExportDestination}");
            break;
    }
}
catch (Exception ex)
{
    Logger.Error($"Export failed: {ex.Message}", ex);
    throw new UserFriendlyException($"Failed to export results: {ex.Message}");
}
```

---

## ?? Filename Token Substitution Examples

```csharp
// Helper method to build filename
private string BuildExportFilename(ExportJob job, DateTime executionTime)
{
    var filename = job.ExportFilename ?? job.Name;
    
    filename = filename.Replace("{{Date}}", executionTime.ToString("yyyyMMdd"));
    filename = filename.Replace("{{DateTime}}", executionTime.ToString("yyyyMMddHHmmss"));
    filename = filename.Replace("{{JobName}}", job.Name);
    filename = filename.Replace("{{DateRange}}", 
        $"{job.StartDate:yyyyMMdd}_{job.EndDate:yyyyMMdd}");
    
    // Add format extension
    var extension = job.ExportFileFormat?.ToLower() switch
    {
        "csv" => ".csv",
        "excel" => ".xlsx",
        "json" => ".json",
        "xml" => ".xml",
        "parquet" => ".parquet",
        "sql" => ".sql",
        _ => ".txt"
    };
    
    return filename + extension;
}

// Examples
// Input: ExportFilename = "Sales_Report_{{Date}}", Format = CSV
// Output: "Sales_Report_20240515.csv"

// Input: ExportFilename = "{{JobName}}_{{DateRange}}", Format = Excel
// Output: "Monthly_Sales_20240401_20240430.xlsx"

// Input: ExportFilename = "Export_{{DateTime}}", Format = JSON
// Output: "Export_20240515143022.json"
```

---

## ??? Database Migration

You'll need to create an EF Core migration:

```powershell
cd src/vectorapp.EntityFrameworkCore
dotnet ef migrations add AddExportJobFields
dotnet ef database update
```

---

## ?? UI Configuration Example

```json
{
  "exportFilename": "Monthly_Sales_{{Date}}",
  "exportFileFormat": "CSV",
  "exportDestination": "FileShare",
  "exportTableName": "SalesExports_Archive",
  "exportStoragePath": "\\\\server\\exports\\sales\\",
  "includeHeaders": true,
  "isActive": true
}
```

---

## ? Recommendations Summary

### Essential Fields to Add
1. ? **ExportFilename** - Filename with token substitution
2. ? **ExportFileFormat** - CSV, Excel, JSON, XML, etc.
3. ? **ExportDestination** - Where to send results

### Highly Recommended
4. ? **ExportTableName** - For database exports
5. ? **ExportStoragePath** - For file/API exports
6. ? **IsActive** - Enable/disable exports

### Optional but Useful
7. ? **IncludeHeaders** - Column headers in export

---

## ?? Related Fields (Already Present)

| Field | Already Present | Used For |
|-------|-----------------|----------|
| `ExportConnectionId` | ? Yes | Target database for SQL exports |
| `ExportDatasetId` | ? Yes | Target dataset (alternative to connection) |
| `StartDate` / `EndDate` | ? Yes | Date range for query filtering |
| `DateRangeSchedule` | ? Yes | Dynamic date calculation |

---

## ?? Next Steps

1. **Add Constants** to `ExportJobConsts.cs`
2. **Add Properties** to `ExportJob.cs` entity
3. **Create Migration** with EF Core
4. **Update DTOs** (`ExportJobDto`, `CreateOrEditExportJobDto`)
5. **Implement Step 8** in `ExecuteExportJobAsync()`
6. **Implement Helper Methods**:
   - `ExportToConnectionAsync()`
   - `ExportToFileShareAsync()`
   - `ExportToAzureBlobAsync()`
   - `ExportViaEmailAsync()`
   - `ExportToApiAsync()`
   - `BuildExportFilename()`
   - `ConvertDataTableToFormat()`

---

**Recommendation: YES, add these fields! They make export jobs complete and flexible.** ?
