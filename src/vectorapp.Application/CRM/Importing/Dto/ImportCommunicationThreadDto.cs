using vectorapp.Configuration;
using vectorapp.crm;
using vectorapp.crm;

using System;
using Abp.AutoMapper;
using vectorapp.DataImporting.Excel;
using vectorapp.crm.Dtos;

namespace vectorapp.crm.Importing.Dto;

[AutoMapTo(typeof(CommunicationThread))]
public class ImportCommunicationThreadDto : ImportFromExcelDto
{
    public string ContactPhoneNumber { get; set; }
    public DateTime LastMessageDtm { get; set; }
    public string MessageTemplateName { get; set; }

    public string ContactFirstName { get; set; }

    public string ContactInformationDisplayProperty { get; set; }

    public Guid? MessageTemplateId { get; set; }
    public Guid? ContactId { get; set; }
    public Guid? ContactInformationId { get; set; }
}