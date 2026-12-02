using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public enum DateSelectorType
{
    None = 0,
    TimePeriod = 1,
    MonthYear = 2,
    Date = 3
}
public class CreateOrEditDashboardDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(DashboardConsts.MaxTitleLength, MinimumLength = DashboardConsts.MinTitleLength)]
    public string Title { get; set; }

    public string Subheading { get; set; }
    public DateSelectorType DateSelector { get; set; }

    /// <summary>JSON array of dynamic parameter definitions.</summary>
    public string DynamicParameter { get; set; }

}
