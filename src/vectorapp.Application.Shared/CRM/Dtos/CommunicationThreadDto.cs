using System;
using Abp.Application.Services.Dto;

namespace vectorapp.crm.Dtos;

public class CommunicationThreadDto : EntityDto<Guid>
{
    public string ContactPhoneNumber { get; set; }

    public DateTime LastMessageDtm { get; set; }

    public Guid? MessageTemplateId { get; set; }

    public Guid? ContactId { get; set; }

    public Guid? ContactInformationId { get; set; }

}