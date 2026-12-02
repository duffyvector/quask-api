using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class GetCommunicationThreadForEditOutput
{
    public CreateOrEditCommunicationThreadDto CommunicationThread { get; set; }

    public string MessageTemplateName { get; set; }

    public string ContactFirstName { get; set; }

    public string ContactInformationDisplayProperty { get; set; }

}