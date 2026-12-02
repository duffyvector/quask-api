using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class GetTextMessageForEditOutput
{
    public CreateOrEditTextMessageDto TextMessage { get; set; }

    public string CommunicationThreadContactPhoneNumber { get; set; }

    public string UserName { get; set; }

    public string MessageTemplateName { get; set; }

}