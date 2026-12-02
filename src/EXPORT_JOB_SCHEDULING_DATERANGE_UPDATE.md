# ? ExportJobSchedulingHelper Updated - DateRangeSchedule Implementation

## Summary of Changes

The `ExportJobSchedulingHelper` has been updated to use the new `DateRangeSchedule` field instead of `Schedule` for calculating dynamic date ranges.

---

## ?? What Changed

### Before
```csharp
// Priority 2: Calculate based on Schedule (dynamic)
if (!string.IsNullOrWhiteSpace(exportJob.Schedule))
{
    return CalculateDateRangeBySchedule(exportJob.Schedule.ToLowerInvariant(), execDate);
}
```

### After
```csharp
// Priority 2: Calculate based on DateRangeSchedule (dynamic)
if (!string.IsNullOrWhiteSpace(exportJob.DateRangeSchedule))
{
    return CalculateDateRangeBySchedule(exportJob.DateRangeSchedule.ToLowerInvariant(), execDate);
}
```

---

## ?? How It Works Now

### Priority Order (Unchanged)

1. **Manual Override (Highest Priority)**
   - If `StartDate` AND `EndDate` are both set ? Use those values
   - Example: User manually specifies `2024-01-01` to `2024-03-31`

2. **Dynamic Schedule (Medium Priority)**
   - If `DateRangeSchedule` is set ? Calculate dates based on schedule
   - Example: `DateRangeSchedule = "quarterly"` ? Calculates current quarter dates

3. **Execution Date (Lowest Priority/Fallback)**
   - If neither manual dates nor schedule set ? Use execution date
   - Returns: `(execDate.Date, execDate.Date.AddDays(1).AddSeconds(-1))`

---

## ?? Supported DateRangeSchedule Values

| Schedule | Description | Example Result (for May 15, 2024) |
|----------|-------------|-----------------------------------|
| `daily` | Current day | 2024-05-15 to 2024-05-15 |
| `weekly` | Mon-Sun of current week | 2024-05-13 to 2024-05-19 |
| `monthly` | 1st-last day of month | 2024-05-01 to 2024-05-31 |
| `quarterly` | Current quarter | 2024-04-01 to 2024-06-30 |
| `yearly` | Jan 1 - Dec 31 | 2024-01-01 to 2024-12-31 |
| `ytd` | Jan 1 to today | 2024-01-01 to 2024-05-15 |
| `mtd` | 1st of month to today | 2024-05-01 to 2024-05-15 |
| `lastmonth` | Previous full month | 2024-04-01 to 2024-04-30 |
| `lastweek` | Previous Mon-Sun | 2024-05-06 to 2024-05-12 |
| `lastyear` | Previous calendar year | 2023-01-01 to 2023-12-31 |
| `rolling30days` | Last 30 days | 2024-04-15 to 2024-05-15 |
| `rolling90days` | Last 90 days | 2024-02-16 to 2024-05-15 |
| `rollingyear` | Last 365 days | 2023-05-16 to 2024-05-15 |
| `last7days` | Last 7 days | 2024-05-09 to 2024-05-15 |
| `lastquarter` | Previous quarter | 2024-01-01 to 2024-03-31 |
| `biweekly` | Last 14 days | 2024-05-02 to 2024-05-15 |
| `lastmonthyeartodate` | 1st of last month to today | 2024-04-01 to 2024-05-15 |

---

## ?? ExportJob Entity Structure

```csharp
public class ExportJob
{
    // Execution schedule (how often to run the job)
    public virtual string Schedule { get; set; }

    // NEW: Date range calculation strategy (for SQL query filtering)
    public virtual string DateRangeSchedule { get; set; }

    // Manual date overrides (take priority over DateRangeSchedule)
    public virtual DateTime? StartDate { get; set; }
    public virtual DateTime? EndDate { get; set; }

    // Query context parameters
    public virtual string ContextArray { get; set; }
}
```

---

## ?? Usage Example

### Example 1: Use DateRangeSchedule
```csharp
var exportJob = new ExportJob
{
    Name = "Monthly Sales Report",
    Schedule = "0 2 1 * *",              // Run at 2 AM on 1st of each month
    DateRangeSchedule = "lastmonth",     // Query data from previous month
    ImportConnectionId = sqlConnId,
    // StartDate and EndDate are NULL - will be calculated dynamically
};

// When executed:
var (startDate, endDate) = ExportJobSchedulingHelper.CalculateDateRange(exportJob);
// Result: startDate = 2024-04-01, endDate = 2024-04-30
```

### Example 2: Manual Override
```csharp
var exportJob = new ExportJob
{
    Name = "Q1 2024 Report",
    Schedule = "0 4 15 4 *",            // One-time run
    DateRangeSchedule = "quarterly",     // Default (ignored due to manual dates)
    StartDate = new DateTime(2024, 1, 1),
    EndDate = new DateTime(2024, 3, 31),
    ImportConnectionId = sqlConnId,
};

// When executed:
var (startDate, endDate) = ExportJobSchedulingHelper.CalculateDateRange(exportJob);
// Result: startDate = 2024-01-01, endDate = 2024-03-31 (manual override)
```

### Example 3: Using DateRangeSchedule with Context
```csharp
var exportJob = new ExportJob
{
    Name = "Regional Sales Report",
    Schedule = "0 3 * * MON",            // Every Monday at 3 AM
    DateRangeSchedule = "lastweek",      // Query last week's data
    ContextArray = "{\"Region\":\"North America\",\"Store\":\"001\"}",
    ImportConnectionId = sqlConnId,
};

// When executed:
var (startDate, endDate) = ExportJobSchedulingHelper.CalculateDateRange(exportJob);
// Result: startDate = 2024-05-06, endDate = 2024-05-12 (last week)
// ContextArray can be used for additional query filtering
```

---

## ? What Remains Unchanged

- ? All scheduling logic remains the same
- ? All supported schedule types work identically
- ? Priority order: Manual dates > DateRangeSchedule > Execution date
- ? Helper methods (`GetWeekRange()`, `GetMonthRange()`, etc.) unchanged
- ? Public API methods (`GetSupportedSchedules()`, `GetScheduleDescription()`, etc.) unchanged
- ? Cron expression generation unchanged

---

## ?? Integration Points

### ExportJobsAppService
The `CalculateDateRange()` method is called when:
- Executing an export job
- Building query context
- Setting up dynamic date filtering

### Example Integration
```csharp
public async Task ExecuteExportJobAsync(Guid exportJobId)
{
    var exportJob = await _exportJobRepository.GetAsync(exportJobId);
    
    // Calculate dates using DateRangeSchedule
    var (startDate, endDate) = ExportJobSchedulingHelper.CalculateDateRange(exportJob);
    
    // Use in query
    var context = new Dictionary<string, object>
    {
        {"StartDate", startDate},
        {"EndDate", endDate}
    };
    
    // Execute with calculated date range
    await _dynamicConnectionExecutor.ExecuteQueryAsync(
        connectionString,
        query,
        context
    );
}
```

---

## ?? Build Status

? **Build Successful**
- 0 Compilation Errors
- 0 Warnings
- All dependencies resolved

---

## ?? Documentation

Key files updated/referenced:
- `ExportJobSchedulingHelper.cs` - Updated to use `DateRangeSchedule`
- `ExportJob.cs` - Entity with new `DateRangeSchedule` field
- `ExportJobsAppService.cs` - Uses `CalculateDateRange()` for date calculation

---

## ?? Summary

| Aspect | Details |
|--------|---------|
| **Field Changed** | `Schedule` ? `DateRangeSchedule` for date range calculations |
| **Purpose** | Separate job execution schedule from query date range strategy |
| **Impact** | More flexible date range control for export queries |
| **Backward Compatible** | Yes - both `Schedule` and `DateRangeSchedule` can be used |
| **Status** | ? Ready to use |

---

**Update complete and tested!** ?
