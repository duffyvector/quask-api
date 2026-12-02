using System;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Input DTO for adding a role to a dashboard
/// </summary>
public class AddRoleToDashboardInput
{
    [Required]
    public Guid DashboardId { get; set; }

    [Required]
    public int RoleId { get; set; }

    /// <summary>
    /// Optional: Specific permissions for this role (e.g., "Read,Edit")
    /// </summary>
    public string Permissions { get; set; }
}

/// <summary>
/// Input DTO for removing a role from a dashboard
/// </summary>
public class RemoveRoleFromDashboardInput
{
    [Required]
    public Guid DashboardId { get; set; }

    [Required]
    public int RoleId { get; set; }
}

/// <summary>
/// Output DTO for dashboard role assignment
/// </summary>
public class DashboardRoleDto
{
    public Guid Id { get; set; }
    public Guid DashboardId { get; set; }
    public int RoleId { get; set; }
    public string RoleName { get; set; }
    public string RoleDisplayName { get; set; }
    public string Permissions { get; set; }
    public DateTime CreationTime { get; set; }
}

/// <summary>
/// Input DTO for getting roles assigned to a dashboard
/// </summary>
public class GetDashboardRolesInput
{
    [Required]
    public Guid DashboardId { get; set; }
}
