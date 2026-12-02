using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetMessagingEndpointForEditOutput
{
    public CreateOrEditMessagingEndpointDto MessagingEndpoint { get; set; }

}