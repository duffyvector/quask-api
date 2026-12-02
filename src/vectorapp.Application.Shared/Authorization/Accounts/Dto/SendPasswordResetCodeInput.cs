using System.ComponentModel.DataAnnotations;
using Abp.Authorization.Users;

namespace vectorapp.Authorization.Accounts.Dto;

public class SendPasswordResetCodeInput
{
    [Required]
    [MaxLength(AbpUserBase.MaxEmailAddressLength)]
    public string EmailAddress { get; set; }
}

