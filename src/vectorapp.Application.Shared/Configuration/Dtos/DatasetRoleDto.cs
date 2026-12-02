using System;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Input DTO for adding a role to a dataset
/// </summary>
public class AddRoleToDatasetInput
{
    [Required]
    public Guid DatasetId { get; set; }

    [Required]
    public int RoleId { get; set; }

}

/// <summary>
/// Input DTO for removing a role from a dataset
/// </summary>
public class RemoveRoleFromDatasetInput
{
    [Required]
    public Guid DatasetId { get; set; }

    [Required]
    public int RoleId { get; set; }
}

/// <summary>
/// Output DTO for dataset role assignment
/// </summary>
public class DatasetRoleDto
{
    public Guid Id { get; set; }
    public Guid DatasetId { get; set; }
    public int RoleId { get; set; }
    public string RoleName { get; set; }
    public string RoleDisplayName { get; set; }
    public DateTime CreationTime { get; set; }
}

/// <summary>
/// Input DTO for getting roles assigned to a dataset
/// </summary>
public class GetDatasetRolesInput
{
    [Required]
    public Guid DatasetId { get; set; }
}
