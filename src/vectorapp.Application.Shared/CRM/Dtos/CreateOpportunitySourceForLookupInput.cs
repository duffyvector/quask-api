using System;
using System.ComponentModel.DataAnnotations;
using vectorapp.crm; // namespace that contains OpportunitySourceConsts

namespace vectorapp.crm.Dtos;

public class CreateOpportunitySourceForLookupInput
{
    [Required]
    [StringLength(OpportunitySourceConsts.MaxNameLength, MinimumLength = OpportunitySourceConsts.MinNameLength)]
    public string Name { get; set; }

    public DateTime? StartDtm { get; set; }

    public DateTime? EndDtm { get; set; }

    [Required]
    [StringLength(OpportunitySourceConsts.MaxCategoryLength, MinimumLength = OpportunitySourceConsts.MinCategoryLength)]
    public string Category { get; set; }
}
