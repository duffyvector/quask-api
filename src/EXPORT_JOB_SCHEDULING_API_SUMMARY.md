# Export Job Scheduling - API Summary

## Overview
The `GetSupportedSchedules()` method is now exposed through the ExportJobsAppService API, allowing frontend applications to populate dropdown lists with the available schedule options.

## New Schedule Types Added
- **LastWeek**: Previous week (Monday to Sunday)
- **LastYear**: Previous calendar year (Jan 1 to Dec 31 of previous year)

## API Method

### GetSupportedSchedules()
```csharp
/// <summary>
/// Gets the list of supported date range schedules for export jobs.
/// Returns schedule types with descriptions for UI dropdown population.
/// </summary>
[AbpAuthorize(AppPermissions.Pages_ExportJobs)]
public virtual Task<List<ScheduleDescriptionDto>> GetSupportedSchedules()
```

**Returns:** `Task<List<ScheduleDescriptionDto>>`

**Authorization:** Requires `Pages_ExportJobs` permission

## ScheduleDescriptionDto

```csharp
public class ScheduleDescriptionDto
{
    /// <summary>
    /// The schedule type identifier (e.g., "daily", "weekly", "monthly").
    /// Store this in ExportJob.DateRangeSchedule.
    /// </summary>
    public string ScheduleType { get; set; }

    /// <summary>
    /// The display name (e.g., "Daily", "Weekly", "Monthly").
    /// </summary>
    public string DisplayName { get; set; }

    /// <summary>
    /// The user-friendly description (e.g., "Every day", "Every week (Monday to Sunday)").
    /// </summary>
    public string Description { get; set; }
}
```

## Example API Response

```json
[
  {
    "scheduleType": "daily",
    "displayName": "Daily",
    "description": "Every day"
  },
  {
    "scheduleType": "weekly",
    "displayName": "Weekly",
    "description": "Every week (Monday to Sunday)"
  },
  {
    "scheduleType": "monthly",
    "displayName": "Monthly",
    "description": "Every month (1st to last day)"
  },
  {
    "scheduleType": "quarterly",
    "displayName": "Quarterly",
    "description": "Every quarter"
  },
  {
    "scheduleType": "yearly",
    "displayName": "Yearly",
    "description": "Every year"
  },
  {
    "scheduleType": "ytd",
    "displayName": "YTD",
    "description": "Year-to-date (Jan 1 to today)"
  },
  {
    "scheduleType": "mtd",
    "displayName": "MTD",
    "description": "Month-to-date (1st to today)"
  },
  {
    "scheduleType": "lastmonth",
    "displayName": "LastMonth",
    "description": "Previous month"
  },
  {
    "scheduleType": "lastweek",
    "displayName": "LastWeek",
    "description": "Previous week (Monday to Sunday)"
  },
  {
    "scheduleType": "lastyear",
    "displayName": "LastYear",
    "description": "Previous calendar year"
  },
  {
    "scheduleType": "rolling30days",
    "displayName": "Rolling30Days",
    "description": "Last 30 days"
  },
  {
    "scheduleType": "rolling90days",
    "displayName": "Rolling90Days",
    "description": "Last 90 days"
  },
  {
    "scheduleType": "rollingyear",
    "displayName": "RollingYear",
    "description": "Last 365 days"
  },
  {
    "scheduleType": "last7days",
    "displayName": "Last7Days",
    "description": "Last 7 days"
  },
  {
    "scheduleType": "lastquarter",
    "displayName": "LastQuarter",
    "description": "Previous quarter"
  },
  {
    "scheduleType": "biweekly",
    "displayName": "BiWeekly",
    "description": "Every 2 weeks"
  },
  {
    "scheduleType": "lastmonthyeartodate",
    "displayName": "LastMonthYearToDate",
    "description": "Last month to date"
  }
]
```

## Complete Schedule Types (17 Total)

| Schedule Type | Display Name | Description |
|---|---|---|
| daily | Daily | Every day |
| weekly | Weekly | Every week (Monday to Sunday) |
| monthly | Monthly | Every month (1st to last day) |
| quarterly | Quarterly | Every quarter |
| yearly | Yearly | Every year |
| ytd | YTD | Year-to-date (Jan 1 to today) |
| mtd | MTD | Month-to-date (1st to today) |
| lastmonth | LastMonth | Previous month |
| lastweek | LastWeek | Previous week (Monday to Sunday) |
| lastyear | LastYear | Previous calendar year |
| rolling30days | Rolling30Days | Last 30 days |
| rolling90days | Rolling90Days | Last 90 days |
| rollingyear | RollingYear | Last 365 days |
| last7days | Last7Days | Last 7 days |
| lastquarter | LastQuarter | Previous quarter |
| biweekly | BiWeekly | Every 2 weeks |
| lastmonthyeartodate | LastMonthYearToDate | Last month to date |

## Usage Example (Frontend)

### Angular/TypeScript
```typescript
// Call the API to get supported schedules
this.exportJobsService.getSupportedSchedules().subscribe(schedules => {
  // Populate dropdown
  this.scheduleOptions = schedules;
  
  // In your template, bind like:
  // <select [(ngModel)]="exportJob.dateRangeSchedule">
  //   <option *ngFor="let schedule of scheduleOptions" 
  //           [value]="schedule.scheduleType">
  //     {{ schedule.displayName }} - {{ schedule.description }}
  //   </option>
  // </select>
});
```

### Razor Pages (C#)
```csharp
// In your PageModel
var schedules = await _exportJobsAppService.GetSupportedSchedules();

// Pass to view
ViewBag.Schedules = schedules;
```

```html
<!-- In your .cshtml -->
<select asp-for="ExportJob.DateRangeSchedule">
  @foreach (var schedule in ViewBag.Schedules)
  {
    <option value="@schedule.ScheduleType">
      @schedule.DisplayName - @schedule.Description
    </option>
  }
</select>
```

## Files Modified/Created

| File | Change | Purpose |
|---|---|---|
| `ExportJobSchedulingHelper.cs` | Added `LastWeek` and `LastYear` schedules | Support new date range types |
| `IExportJobsAppService.cs` | Added `GetSupportedSchedules()` method | Expose schedules via API |
| `ExportJobsAppService.cs` | Implemented `GetSupportedSchedules()` | Build and return schedule DTOs |
| `ScheduleDescriptionDto.cs` | Created new DTO class | Define response structure for API |

## Implementation Details

### How GetSupportedSchedules Works

1. **Gets all supported schedules** from `ExportJobSchedulingHelper.GetSupportedSchedules()`
2. **For each schedule**, retrieves the description via `ExportJobSchedulingHelper.GetScheduleDescription()`
3. **Creates a ScheduleDescriptionDto** with:
   - `ScheduleType`: Lowercase identifier (what gets stored in `ExportJob.DateRangeSchedule`)
   - `DisplayName`: The display name from the helper's list
   - `Description`: User-friendly description
4. **Returns the list** as a Task for async consumption

### Authorization
The method is decorated with `[AbpAuthorize(AppPermissions.Pages_ExportJobs)]`, so it requires the standard ExportJobs permission.

## Date Range Calculations

Each schedule type now calculates date ranges dynamically:

### New Additions

**LastWeek**
- Calculates the current week's Monday-Sunday
- Subtracts 7 days to get the previous week
- Returns: (Previous Monday, Previous Sunday)

**LastYear**
- Takes the current year and subtracts 1
- Returns: (January 1 of previous year, December 31 of previous year)

### Example Calculations (as of January 15, 2025)

| Schedule | Start Date | End Date |
|---|---|---|
| daily | 2025-01-15 | 2025-01-15 |
| weekly | 2025-01-13 (Mon) | 2025-01-19 (Sun) |
| monthly | 2025-01-01 | 2025-01-31 |
| lastmonth | 2024-12-01 | 2024-12-31 |
| lastweek | 2025-01-06 (Mon) | 2025-01-12 (Sun) |
| lastyear | 2024-01-01 | 2024-12-31 |
| ytd | 2025-01-01 | 2025-01-15 |
| rolling30days | 2024-12-16 | 2025-01-15 |

## Testing the API

### Using cURL
```bash
curl -X GET "https://yourapp/api/services/app/exportJobs/GetSupportedSchedules" \
  -H "Authorization: Bearer <your-token>" \
  -H "Content-Type: application/json"
```

### Using Postman
1. **Method**: GET
2. **URL**: `https://yourapp/api/services/app/exportJobs/GetSupportedSchedules`
3. **Headers**: 
   - `Authorization: Bearer <token>`
   - `Content-Type: application/json`
4. **Response**: List of ScheduleDescriptionDto objects

## Notes

- The `ScheduleType` field should be stored in `ExportJob.DateRangeSchedule` (PascalCase in memory, lowercase when stored)
- The helper handles case-insensitive matching, so "Daily", "daily", and "DAILY" all work
- All schedule calculations are timezone-aware (uses `DateTime.Now` internally)
- The API method is non-async (returns completed Task) for simplicity, but can be used with async/await
