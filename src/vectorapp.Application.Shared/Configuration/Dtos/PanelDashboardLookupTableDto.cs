using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class PanelDashboardLookupTableDto
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; }
}