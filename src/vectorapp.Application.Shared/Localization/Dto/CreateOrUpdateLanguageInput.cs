using System.ComponentModel.DataAnnotations;

namespace vectorapp.Localization.Dto;

public class CreateOrUpdateLanguageInput
{
    [Required]
    public ApplicationLanguageEditDto Language { get; set; }
}

