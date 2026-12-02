using Abp.AutoMapper;
using vectorapp.Organizations.Dto;

namespace vectorapp.Maui.Models.User;

[AutoMapFrom(typeof(OrganizationUnitDto))]
public class OrganizationUnitModel : OrganizationUnitDto
{
    public bool IsAssigned { get; set; }
}