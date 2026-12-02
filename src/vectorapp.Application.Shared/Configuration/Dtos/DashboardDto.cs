using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class DashboardDto : EntityDto<Guid>
{
    public string Title { get; set; }
    public string Subheading { get; set; }
    public DateSelectorType DateSelector { get; set; }

    /// <summary>JSON array of dynamic parameter definitions.</summary>
    public string DynamicParameter { get; set; }

}