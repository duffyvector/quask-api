using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetAssetForEditOutput
{
    public CreateOrEditAssetDto Asset { get; set; }

    public string DocumentFileName { get; set; }

}