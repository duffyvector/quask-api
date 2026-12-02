# ? ExportJob Enhancement - Quick Implementation Guide

## TL;DR - What to Add

**YES, add filename!** And here's the minimal recommended set:

```csharp
// Add to ExportJob.cs
public virtual string ExportFilename { get; set; }      // "Sales_{{Date}}"
public virtual string ExportFileFormat { get; set; }    // "CSV", "Excel", "JSON"
public virtual string ExportDestination { get; set; }   // "Database", "FileShare", etc.
public virtual string ExportTableName { get; set; }     // For DB exports
public virtual string ExportStoragePath { get; set; }   // For file exports
public virtual bool IsActive { get; set; } = true;      // Enable/disable
```

---

## Implementation Phases

### Phase 1: Add Constants (5 minutes)

**File:** `src/vectorapp.Core.Shared/Configuration/ExportJobConsts.cs`

```csharp
public class ExportJobConsts
{
    // Existing...
    public const int MaxContextArrayLength = 10000;

    // ADD THESE:
    public const int MinFilenameLength = 1;
    public const int MaxFilenameLength = 255;

    public const int MaxFormatLength = 20;
    public const int MaxDestinationLength = 20;
    public const int MaxTableNameLength = 255;
    public const int MaxStoragePathLength = 1024;
}
```

### Phase 2: Add Entity Fields (10 minutes)

**File:** `src/vectorapp.Core/Configuration/ExportJob.cs`

```csharp
/// <summary>
/// Filename for exports. Supports tokens: {{Date}}, {{DateTime}}, {{JobName}}
/// Example: "Sales_Report_{{Date}}" ? "Sales_Report_20240515.csv"
/// </summary>
[StringLength(ExportJobConsts.MaxFilenameLength)]
public virtual string ExportFilename { get; set; }

/// <summary>
/// Export format: CSV, Excel, JSON, XML, Parquet, SQL
/// </summary>
[StringLength(ExportJobConsts.MaxFormatLength)]
public virtual string ExportFileFormat { get; set; } = "CSV";

/// <summary>
/// Where to export: Database, AzureBlob, FileShare, Email, API
/// </summary>
[StringLength(ExportJobConsts.MaxDestinationLength)]
public virtual string ExportDestination { get; set; } = "Database";

/// <summary>
/// Target table for database exports
/// </summary>
[StringLength(ExportJobConsts.MaxTableNameLength)]
public virtual string ExportTableName { get; set; }

/// <summary>
/// Path/endpoint for file exports or APIs
/// </summary>
[StringLength(ExportJobConsts.MaxStoragePathLength)]
public virtual string ExportStoragePath { get; set; }

/// <summary>
/// Include column headers in export file
/// </summary>
public virtual bool IncludeHeaders { get; set; } = true;

/// <summary>
/// Whether this export job is active
/// </summary>
public virtual bool IsActive { get; set; } = true;
```

### Phase 3: Create Migration (5 minutes)

```powershell
cd src/vectorapp.EntityFrameworkCore
dotnet ef migrations add AddExportJobFields
dotnet ef database update
```

### Phase 4: Update DTOs (10 minutes)

**Update:** `ExportJobDto.cs`, `CreateOrEditExportJobDto.cs`

Add same properties as entity

### Phase 5: Implement Step 8 (30-60 minutes)

**File:** `ExportJobsAppService.cs`

```csharp
// Step 8: Export results
if (!exportJob.IsActive)
{
    Logger.Info("Export job is inactive.");
    return;
}

try
{
    switch (exportJob.ExportDestination?.ToLowerInvariant())
    {
        case "database":
            await ExportToDatabaseAsync(exportJob, resultData);
            break;
        case "fileshare":
            await ExportToFileShareAsync(exportJob, resultData);
            break;
        // Add other destinations as needed
        default:
            Logger.Warn($"Unknown destination: {exportJob.ExportDestination}");
            break;
    }
}
catch (Exception ex)
{
    Logger.Error($"Export failed: {ex.Message}", ex);
    throw;
}
```

---

## Priority Recommendation

### Minimum (Just Filename)
```csharp
public virtual string ExportFilename { get; set; }  // 2 fields
public virtual bool IsActive { get; set; } = true;
```

### Recommended (Filename + Format + Destination)
```csharp
public virtual string ExportFilename { get; set; }       // 5 fields
public virtual string ExportFileFormat { get; set; } = "CSV";
public virtual string ExportDestination { get; set; } = "Database";
public virtual string ExportTableName { get; set; }
public virtual string ExportStoragePath { get; set; }
public virtual bool IsActive { get; set; } = true;
```

### Full-Featured (All 7 Fields)
```csharp
// ... all 7 fields as shown in Phase 2
```

---

## Quick Reference

| Field | Purpose | Example | Phase |
|-------|---------|---------|-------|
| `ExportFilename` | Output filename | `"Sales_{{Date}}"` | 1 |
| `ExportFileFormat` | File format | `"CSV"` | 1 |
| `ExportDestination` | Where to save | `"FileShare"` | 1 |
| `ExportTableName` | DB table | `"SalesExports"` | 2 |
| `ExportStoragePath` | Path/endpoint | `"\\\\server\\exports"` | 2 |
| `IncludeHeaders` | Column headers | `true` | 2 |
| `IsActive` | Enable/disable | `true` | 2 |

---

## Files to Modify

| # | File | Task | Time |
|---|------|------|------|
| 1 | `ExportJobConsts.cs` | Add constants | 5 min |
| 2 | `ExportJob.cs` | Add entity fields | 10 min |
| 3 | `ExportJobDto.cs` | Add DTO properties | 5 min |
| 4 | `CreateOrEditExportJobDto.cs` | Add DTO properties | 5 min |
| 5 | Database | Create migration | 5 min |
| 6 | `ExportJobsAppService.cs` | Implement Step 8 | 30-60 min |

**Total Time: ~60-90 minutes**

---

## Answer to Your Question

> I think we may need a filename for the export file as well added to the ExportJob, but let me know what you think.

**YES! 100% agree.** 

### Why:
- ? Filename is essential for file exports
- ? Supports dynamic token substitution (timestamps, job name, etc.)
- ? Makes it flexible for different destinations
- ? Professional output (not cryptic filenames)

### Recommendation:
Add **7 fields** (as shown above) for complete export functionality. Minimum is **3 fields** (filename + format + destination).

---

**See `EXPORT_JOB_ENHANCEMENT_ANALYSIS.md` for complete details.** ?
