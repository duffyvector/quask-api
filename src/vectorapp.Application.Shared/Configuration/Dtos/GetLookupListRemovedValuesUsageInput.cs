using System;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetLookupListRemovedValuesUsageInput
{
    [Required]
    public Guid LookupListId { get; set; }

    public string ProposedLookupValues { get; set; }
}
