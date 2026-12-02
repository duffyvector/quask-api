# Quick Reference: Export Job Scheduling API

## What Was Added

? **GetSupportedSchedules()** - New API method to get all schedule types  
? **LastWeek** - New schedule: Previous week (Monday to Sunday)  
? **LastYear** - New schedule: Previous calendar year  
? **ScheduleDescriptionDto** - New DTO for schedule information  

## How to Access in Frontend

### Razor Pages (C#)
```csharp
public class ExportJobModel : PageModel
{
    private readonly IExportJobsAppService _exportJobsAppService;
    
    public List<ScheduleDescriptionDto> Schedules { get; set; }
    
    public async Task OnGetAsync()
    {
        // Get all supported schedules
        Schedules = await _exportJobsAppService.GetSupportedSchedules();
    }
}
```

```html
<!-- In .cshtml -->
<select asp-for="ExportJob.DateRangeSchedule" class="form-control">
  <option value="">-- Select Schedule --</option>
  @foreach (var schedule in Model.Schedules)
  {
    <option value="@schedule.ScheduleType" title="@schedule.Description">
      @schedule.DisplayName
    </option>
  }
</select>
```

### API Call (JavaScript/Fetch)
```javascript
async function getSchedules() {
  const response = await fetch('/api/services/app/exportJobs/GetSupportedSchedules', {
    method: 'GET',
    headers: {
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json'
    }
  });
  
  const schedules = await response.json();
  return schedules;
  
  // Response structure:
  // [
  //   { scheduleType: 'daily', displayName: 'Daily', description: 'Every day' },
  //   { scheduleType: 'lastweek', displayName: 'LastWeek', description: 'Previous week (Monday to Sunday)' },
  //   ...
  // ]
}
```

## All 17 Supported Schedules

```
Daily, Weekly, Monthly, Quarterly, Yearly
YTD, MTD
LastMonth, LastWeek, LastYear (NEW!)
Rolling30Days, Rolling90Days, RollingYear
Last7Days, LastQuarter, BiWeekly
LastMonthYearToDate
```

## Using in ExportJob

```csharp
var exportJob = new ExportJob
{
    Name = "Weekly Report",
    Schedule = "0 2 ? * MON",  // Execution schedule (Cron) - 2 AM every Monday
    DateRangeSchedule = "weekly",  // Data range schedule - This week's data
    // Result: Job runs at 2 AM Mondays with Monday-Sunday data
};
```

## Files Involved

| Component | File | Purpose |
|-----------|------|---------|
| **Helper** | `ExportJobSchedulingHelper.cs` | Calculate date ranges, store schedule types |
| **DTO** | `ScheduleDescriptionDto.cs` | API response structure |
| **Interface** | `IExportJobsAppService.cs` | Define API method contract |
| **Service** | `ExportJobsAppService.cs` | Implement API method |

## Key Points

? The method is **async-ready** (returns `Task<List<>>`)  
? Requires **ExportJobs permission** (standard authorization)  
? Returns **17 schedule types** with descriptions  
? **CaseSensitive**  storage, case-insensitive matching  
? Can be called from **frontend or backend**  

## Example Response

```json
{
  "result": [
    { "scheduleType": "daily", "displayName": "Daily", "description": "Every day" },
    { "scheduleType": "weekly", "displayName": "Weekly", "description": "Every week (Monday to Sunday)" },
    { "scheduleType": "lastweek", "displayName": "LastWeek", "description": "Previous week (Monday to Sunday)" },
    { "scheduleType": "lastyear", "displayName": "LastYear", "description": "Previous calendar year" }
  ],
  "success": true
}
```

---

**Build Status:** ? Successful  
**Tests:** Ready for frontend integration
