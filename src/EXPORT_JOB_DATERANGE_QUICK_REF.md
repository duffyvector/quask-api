# ? DateRangeSchedule Update - Quick Reference

## Change Summary
Updated `ExportJobSchedulingHelper.CalculateDateRange()` to use `DateRangeSchedule` field instead of `Schedule` field.

---

## Before vs After

### Before
```csharp
if (!string.IsNullOrWhiteSpace(exportJob.Schedule))
{
    return CalculateDateRangeBySchedule(exportJob.Schedule.ToLowerInvariant(), execDate);
}
```

### After
```csharp
if (!string.IsNullOrWhiteSpace(exportJob.DateRangeSchedule))
{
    return CalculateDateRangeBySchedule(exportJob.DateRangeSchedule.ToLowerInvariant(), execDate);
}
```

---

## How It Works

**Priority Order:**
1. Manual `StartDate` + `EndDate` (if both set) ? **Highest**
2. `DateRangeSchedule` (dynamic calculation)
3. Execution date (fallback) ? **Lowest**

---

## Field Usage

| Field | Purpose |
|-------|---------|
| `Schedule` | How often job runs (Cron expression: `0 2 * * *`) |
| `DateRangeSchedule` | How to calculate query dates (`"quarterly"`, `"lastmonth"`, etc.) |
| `StartDate` / `EndDate` | Manual override dates (takes priority over DateRangeSchedule) |
| `ContextArray` | Additional query parameters (JSON) |

---

## Common DateRangeSchedule Values

```
"daily"                 ? Current day
"weekly"                ? Current week (Mon-Sun)
"monthly"               ? Current month
"quarterly"             ? Current quarter
"yearly"                ? Current year
"ytd"                   ? Year-to-date
"mtd"                   ? Month-to-date
"lastmonth"             ? Previous month
"lastweek"              ? Previous week
"lastyear"              ? Previous year
"rolling30days"         ? Last 30 days
"rolling90days"         ? Last 90 days
"rollingyear"           ? Last 365 days
```

---

## Quick Example

```csharp
var exportJob = new ExportJob
{
    Schedule = "0 2 1 * *",         // Run at 2 AM on 1st of month
    DateRangeSchedule = "lastmonth", // Query previous month's data
};

var (startDate, endDate) = 
    ExportJobSchedulingHelper.CalculateDateRange(exportJob);
// Returns: previous month's dates
```

---

## Status
? **Build Successful** - Ready to use!

---

See `EXPORT_JOB_SCHEDULING_DATERANGE_UPDATE.md` for complete details.
