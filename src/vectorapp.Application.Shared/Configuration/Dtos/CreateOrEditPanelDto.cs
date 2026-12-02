using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditPanelDto : EntityDto<Guid?>
{
    public string Header { get; set; }

    public string Settings { get; set; }

    public string Footer { get; set; }

    [Required]
    [StringLength(PanelConsts.MaxNameLength, MinimumLength = PanelConsts.MinNameLength)]
    public string Name { get; set; }

    public Guid? DashboardId { get; set; }

    [Required]
    [StringLength(30, MinimumLength = 1)]
    public string DisplayType { get; set; }
    public string HtmlTemplate { get; set; }


}