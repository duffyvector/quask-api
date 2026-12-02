using Abp.Application.Services.Dto;
using System;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class ConnectionDto : EntityDto<Guid>
{
    public string Name { get; set; }

    public string Configuration { get; set; }

    public string ConnectionType { get; set; }
    public string TwilioAccountSid { get; set; }
    public string TwilioAuthToken { get; set; }
    public string TwilioFromNumber { get; set; }
    public string TwilioMessageService { get; set; }
    public bool IsActive { get; set; }

}