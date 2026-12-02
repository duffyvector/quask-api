using System;
using System.Collections.Generic;
using System.Linq;
using vectorapp.Configuration;

namespace vectorapp.Configuration.Helpers;

/// <summary>
/// Helper class for calculating date ranges based on ExportJob schedule types.
/// Supports automatic date range calculation for recurring jobs without requiring manual StartDate/EndDate updates.
/// </summary>
public static class ExportJobSchedulingHelper
{
    /// <summary>
    /// Calculates the date range for an ExportJob based on its DateRangeSchedule property.
    /// If StartDate and EndDate are explicitly set, they take priority (for manual overrides).
    /// Otherwise, uses the DateRangeSchedule to calculate the range based on the execution date.
    /// </summary>
    /// <param name="exportJob">The export job to calculate dates for</param>
    /// <param name="executionDate">The date when the job is being executed (defaults to today)</param>
    /// <returns>Tuple of (StartDate, EndDate)</returns>
    public static (DateTime StartDate, DateTime EndDate) CalculateDateRange(
        ExportJob exportJob,
        DateTime? executionDate = null)
    {
        if (exportJob == null)
            throw new ArgumentNullException(nameof(exportJob));

        var execDate = executionDate ?? DateTime.Now;

        // Priority 1: If both StartDate and EndDate are explicitly set, use them (static override)
        if (exportJob.StartDate.HasValue && exportJob.EndDate.HasValue)
        {
            return (exportJob.StartDate.Value, exportJob.EndDate.Value);
        }

        // Priority 2: Calculate based on DateRangeSchedule (dynamic)
        if (!string.IsNullOrWhiteSpace(exportJob.DateRangeSchedule))
        {
            return CalculateDateRangeBySchedule(exportJob.DateRangeSchedule.ToLowerInvariant(), execDate);
        }

        // Fallback: Use execution date as both start and end
        return (execDate.Date, execDate.Date.AddDays(1).AddSeconds(-1));
    }

    /// <summary>
    /// Calculates date range based on schedule type.
    /// </summary>
    private static (DateTime StartDate, DateTime EndDate) CalculateDateRangeBySchedule(
        string schedule,
        DateTime executionDate)
    {
        var today = executionDate.Date;

        return schedule switch
        {
            // Daily: Just the execution date
            "daily" => (today, today.AddDays(1).AddSeconds(-1)),

            // Weekly: Monday to Sunday of the week containing execution date
            "weekly" => GetWeekRange(today),

            // Monthly: 1st to last day of the month
            "monthly" => GetMonthRange(today),

            // Quarterly: 1st day of quarter to last day of quarter
            "quarterly" => GetQuarterRange(today),

            // Yearly: January 1 to December 31
            "yearly" => GetYearRange(today),

            // YTD (Year-To-Date): January 1 to execution date
            "ytd" => (new DateTime(today.Year, 1, 1), today),

            // MTD (Month-To-Date): 1st of month to execution date
            "mtd" => (new DateTime(today.Year, today.Month, 1), today),

            // Last Month: 1st to last day of previous month
            "lastmonth" => GetLastMonthRange(today),

            // Rolling 30 Days: Last 30 days including today
            "rolling30days" => (today.AddDays(-30), today),

            // Rolling 90 Days: Last 90 days including today
            "rolling90days" => (today.AddDays(-90), today),

            // Rolling Year: Last 365 days
            "rollingyear" => (today.AddDays(-365), today),

            // Last 7 Days: Last week including today
            "last7days" => (today.AddDays(-7), today),

            // Last Quarter: Previous 3 months
            "lastquarter" => GetLastQuarterRange(today),

            // Bi-Weekly: 14 days including today
            "biweekly" => (today.AddDays(-14), today),

            // Last Month Year-To-Date: 1st of previous month to today
            "lastmonthyeartodate" => (new DateTime(today.Year, today.Month == 1 ? 12 : today.Month - 1, 1), today),

            // Last Week: Previous 7 days (last Monday to last Sunday)
            "lastweek" => GetLastWeekRange(today),

            // Last Year: Previous calendar year (Jan 1 to Dec 31 of previous year)
            "lastyear" => GetLastYearRange(today),

            // Custom format support: if it looks like a schedule pattern, try to parse it
            _ => ParseCustomSchedule(schedule, today)
        };
    }

    /// <summary>
    /// Gets the date range for the week containing the execution date (Monday to Sunday).
    /// </summary>
    private static (DateTime, DateTime) GetWeekRange(DateTime date)
    {
        var dayOfWeek = (int)date.DayOfWeek;
        var daysFromMonday = dayOfWeek == 0 ? 6 : dayOfWeek - 1; // Convert Sunday=0 to Sunday=6
        var monday = date.AddDays(-daysFromMonday);
        var sunday = monday.AddDays(6);
        return (monday, sunday);
    }

    /// <summary>
    /// Gets the date range for the month containing the execution date (1st to last day).
    /// </summary>
    private static (DateTime, DateTime) GetMonthRange(DateTime date)
    {
        var firstDay = new DateTime(date.Year, date.Month, 1);
        var lastDay = firstDay.AddMonths(1).AddDays(-1);
        return (firstDay, lastDay);
    }

    /// <summary>
    /// Gets the date range for the quarter containing the execution date.
    /// Q1: 1/1-3/31, Q2: 4/1-6/30, Q3: 7/1-9/30, Q4: 10/1-12/31
    /// </summary>
    private static (DateTime, DateTime) GetQuarterRange(DateTime date)
    {
        var quarter = (date.Month - 1) / 3;
        var firstMonth = quarter * 3 + 1;
        var firstDay = new DateTime(date.Year, firstMonth, 1);
        var lastDay = firstDay.AddMonths(3).AddDays(-1);
        return (firstDay, lastDay);
    }

    /// <summary>
    /// Gets the date range for the entire year.
    /// </summary>
    private static (DateTime, DateTime) GetYearRange(DateTime date)
    {
        var firstDay = new DateTime(date.Year, 1, 1);
        var lastDay = new DateTime(date.Year, 12, 31);
        return (firstDay, lastDay);
    }

    /// <summary>
    /// Gets the date range for the previous month.
    /// </summary>
    private static (DateTime, DateTime) GetLastMonthRange(DateTime date)
    {
        var lastMonth = date.AddMonths(-1);
        var firstDay = new DateTime(lastMonth.Year, lastMonth.Month, 1);
        var lastDay = firstDay.AddMonths(1).AddDays(-1);
        return (firstDay, lastDay);
    }

    /// <summary>
    /// Gets the date range for the previous quarter.
    /// </summary>
    private static (DateTime, DateTime) GetLastQuarterRange(DateTime date)
    {
        var quarterMonth = ((date.Month - 1) / 3) * 3;
        var quarterStartDate = new DateTime(date.Year, quarterMonth == 0 ? 10 : quarterMonth - 2, 1);

        if (quarterMonth == 0)
            quarterStartDate = new DateTime(date.Year - 1, 10, 1);

        var quarterEndDate = quarterStartDate.AddMonths(3).AddDays(-1);
        return (quarterStartDate, quarterEndDate);
    }

    /// <summary>
    /// Gets the date range for the previous week (Monday to Sunday).
    /// </summary>
    private static (DateTime, DateTime) GetLastWeekRange(DateTime date)
    {
        // Get the range for the current week
        var (currentWeekMonday, currentWeekSunday) = GetWeekRange(date);

        // Subtract 7 days to get the previous week
        var lastWeekMonday = currentWeekMonday.AddDays(-7);
        var lastWeekSunday = currentWeekSunday.AddDays(-7);

        return (lastWeekMonday, lastWeekSunday);
    }

    /// <summary>
    /// Gets the date range for the previous calendar year (Jan 1 to Dec 31 of previous year).
    /// </summary>
    private static (DateTime, DateTime) GetLastYearRange(DateTime date)
    {
        var lastYear = date.Year - 1;
        var firstDay = new DateTime(lastYear, 1, 1);
        var lastDay = new DateTime(lastYear, 12, 31);
        return (firstDay, lastDay);
    }

    /// <summary>
    /// Parses custom schedule formats.
    /// Supports formats like: "last7days", "rolling30days", etc.
    /// </summary>
    private static (DateTime, DateTime) ParseCustomSchedule(string schedule, DateTime today)
    {
        // Try to extract a number from the schedule
        var number = ExtractNumber(schedule);

        if (schedule.Contains("day") && number > 0)
            return (today.AddDays(-number), today);

        if (schedule.Contains("week") && number > 0)
            return (today.AddDays(-number * 7), today);

        if (schedule.Contains("month") && number > 0)
            return (today.AddMonths(-number), today);

        // Default: use execution date as both start and end
        return (today, today);
    }

    /// <summary>
    /// Extracts the first number found in the schedule string.
    /// </summary>
    private static int ExtractNumber(string schedule)
    {
        var numberStr = new string(schedule.Where(char.IsDigit).ToArray());
        return string.IsNullOrEmpty(numberStr) ? 0 : int.Parse(numberStr);
    }

    /// <summary>
    /// Gets a list of supported schedule types.
    /// </summary>
    public static List<string> GetSupportedSchedules()
    {
        return new List<string>
        {
            "Daily",
            "Weekly",
            "Monthly",
            "Quarterly",
            "Yearly",
            "YTD",
            "MTD",
            "LastMonth",
            "LastWeek",
            "LastYear",
            "Rolling30Days",
            "Rolling90Days",
            "RollingYear",
            "Last7Days",
            "LastQuarter",
            "BiWeekly",
            "LastMonthYearToDate"
        };
    }

    /// <summary>
    /// Gets a description of a schedule type for UI display.
    /// </summary>
    public static string GetScheduleDescription(string schedule)
    {
        return schedule?.ToLowerInvariant() switch
        {
            "daily" => "Every day",
            "weekly" => "Every week (Monday to Sunday)",
            "monthly" => "Every month (1st to last day)",
            "quarterly" => "Every quarter",
            "yearly" => "Every year",
            "ytd" => "Year-to-date (Jan 1 to today)",
            "mtd" => "Month-to-date (1st to today)",
            "lastmonth" => "Previous month",
            "rolling30days" => "Last 30 days",
            "rolling90days" => "Last 90 days",
            "rollingyear" => "Last 365 days",
            "last7days" => "Last 7 days",
            "lastquarter" => "Previous quarter",
            "biweekly" => "Every 2 weeks",
            "lastmonthyeartodate" => "Last month to date",
            "lastweek" => "Previous week (Monday to Sunday)",
            "lastyear" => "Previous calendar year",
            _ => "Custom"
        };
    }

    /// <summary>
    /// Validates if a schedule string is recognized.
    /// </summary>
    public static bool IsValidSchedule(string schedule)
    {
        if (string.IsNullOrWhiteSpace(schedule))
            return false;

        return GetSupportedSchedules()
            .Any(s => s.Equals(schedule, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Gets the Cron expression for scheduling this job to run automatically.
    /// Note: Not all schedule types have Cron expressions. Rolling/dynamic ranges return null.
    /// </summary>
    public static string GetCronExpression(string schedule)
    {
        return schedule?.ToLowerInvariant() switch
        {
            "daily" => "0 2 * * *",              // 2 AM every day
            "weekly" => "0 2 ? * MON",           // 2 AM every Monday
            "monthly" => "0 2 1 * *",            // 2 AM on 1st of every month
            "quarterly" => "0 2 1 1,4,7,10 *",   // 2 AM on 1st of Jan, Apr, Jul, Oct
            "yearly" => "0 2 1 1 *",             // 2 AM on Jan 1st
            // Note: lastmonthyeartodate is dynamic (depends on current date) - no fixed Cron
            _ => null                             // No automatic cron for other schedules
        };
    }
}
