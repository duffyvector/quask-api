using System.ComponentModel.DataAnnotations;

namespace vectorapp.Authorization.Users.Dto;

public class ChangeUserLanguageDto
{
    [Required]
    public string LanguageName { get; set; }
}

