using Abp.AutoMapper;
using vectorapp.Authorization.Users.Dto;

namespace vectorapp.Maui.Models.User;

[AutoMapFrom(typeof(UserListDto))]
public class UserListModel : UserListDto
{
    public string Photo { get; set; }

    public string FullName => Name + " " + Surname;
}