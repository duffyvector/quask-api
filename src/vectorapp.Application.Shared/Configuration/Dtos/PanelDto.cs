using Abp.Application.Services.Dto;
using System;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class PanelDto : EntityDto<Guid>
{
    public string Header { get; set; }

    public string Footer { get; set; }

    public string Name { get; set; }
    public string Settings { get; set; }

    public Guid? DashboardId { get; set; }
    public string DisplayType { get; set; }
    public string HtmlTemplate { get; set; }

}