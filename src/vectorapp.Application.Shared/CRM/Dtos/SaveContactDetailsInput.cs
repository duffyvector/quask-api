using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class SaveContactDetailsInput
{
    [Required]
    public CreateOrEditContactDto Contact { get; set; }

    public List<CreateOrEditContactInformationDto> ContactInformations { get; set; } = new();
}
