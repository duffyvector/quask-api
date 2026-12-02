using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetAssetRepoForEditOutput
{
    public CreateOrEditAssetRepoDto AssetRepo { get; set; }


public string DocumentFileName { get; set; }
		
		
}
