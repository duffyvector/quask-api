using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditConnectionDto : EntityDto<Guid?>
{

    public string Name { get; set; }

    public string Configuration { get; set; }

    [StringLength(ConnectionConsts.MaxConnectionTypeLength, MinimumLength = ConnectionConsts.MinConnectionTypeLength)]
    public string ConnectionType { get; set; }
    [StringLength(100)]
    public virtual string TwilioAccountSid { get; set; }
    [StringLength(100)]
    public virtual string TwilioAuthToken { get; set; }
    [StringLength(20)]
    public virtual string TwilioFromNumber { get; set; }
    [StringLength(100)]
    public virtual string TwilioMessageService { get; set; }

    public bool IsActive { get; set; } = true;

}