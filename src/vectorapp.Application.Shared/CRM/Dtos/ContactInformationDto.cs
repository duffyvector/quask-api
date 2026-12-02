using System;
using Abp.Application.Services.Dto;

namespace vectorapp.crm.Dtos;

public class ContactInformationDto : EntityDto<Guid>
{
    public string Type { get; set; }

    public string Value { get; set; }

    public string Label { get; set; }

    public bool IsActive { get; set; }

    public bool IsPrimary { get; set; }

    public DateTime VerificationDtm { get; set; }

    public string VerificationStatus { get; set; }

    public string VerificationSource { get; set; }

    public bool OptedOut { get; set; }

    public DateTime OptedOutDtm { get; set; }

    public string OptedOutNotes { get; set; }

    public string NormalizedValue { get; set; }

    public Guid? ContactId { get; set; }

}