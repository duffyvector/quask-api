using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;
using vectorapp.crm;

namespace vectorapp.crm.Dtos;

public class CreateOrEditCommunicationThreadDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(CommunicationThreadConsts.MaxContactPhoneNumberLength, MinimumLength = CommunicationThreadConsts.MinContactPhoneNumberLength)]
    public string ContactPhoneNumber { get; set; }

    public DateTime LastMessageDtm { get; set; }

    public Guid? MessageTemplateId { get; set; }

    public Guid? ContactId { get; set; }

    public Guid? ContactInformationId { get; set; }

}