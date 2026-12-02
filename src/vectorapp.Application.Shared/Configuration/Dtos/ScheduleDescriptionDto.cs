using System;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// DTO for schedule type descriptions used in UI dropdowns and LOVs.
/// </summary>
public class ScheduleDescriptionDto
{
    /// <summary>
    /// The schedule type identifier (e.g., "daily", "weekly", "monthly").
    /// This value should be stored in ExportJob.DateRangeSchedule.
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
