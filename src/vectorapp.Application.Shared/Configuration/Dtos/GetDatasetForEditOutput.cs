using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetDatasetForEditOutput
{
    public CreateOrEditDatasetDto Dataset { get; set; }

    public string EmailTemplateName { get; set; }

    public string StorageConnectionName { get; set; }

}