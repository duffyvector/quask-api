using System.ComponentModel.DataAnnotations;
using Abp.Authorization.Users;

namespace vectorapp.Configuration.Host.Dto;

public class SendTestEmailInput
{
    [Required]
    [MaxLength(AbpUserBase.MaxEmailAddressLength)]
    public string EmailAddress { get; set; }
}

