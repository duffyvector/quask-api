using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetPanelForEditOutput
{
    public CreateOrEditPanelDto Panel { get; set; }

    public string DashboardTitle { get; set; }

}