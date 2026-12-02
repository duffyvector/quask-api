using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class GetContactInformationForEditOutput
{
    public CreateOrEditContactInformationDto ContactInformation { get; set; }

    public string ContactFirstName { get; set; }

}