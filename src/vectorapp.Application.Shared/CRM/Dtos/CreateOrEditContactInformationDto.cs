using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;
using vectorapp.crm;

namespace vectorapp.crm.Dtos;

public class CreateOrEditContactInformationDto : EntityDto<Guid?>
{

    [Required]
    [StringLength(ContactInformationConsts.MaxTypeLength, MinimumLength = ContactInformationConsts.MinTypeLength)]
    public string Type { get; set; }

    [StringLength(ContactInformationConsts.MaxValueLength, MinimumLength = ContactInformationConsts.MinValueLength)]
    public string Value { get; set; }

    [StringLength(ContactInformationConsts.MaxLabelLength, MinimumLength = ContactInformationConsts.MinLabelLength)]
    public string Label { get; set; }

    public bool IsActive { get; set; }

    public bool IsPrimary { get; set; }

    public DateTime VerificationDtm { get; set; }

    [StringLength(ContactInformationConsts.MaxVerificationStatusLength, MinimumLength = ContactInformationConsts.MinVerificationStatusLength)]
    public string VerificationStatus { get; set; }

    [StringLength(ContactInformationConsts.MaxVerificationSourceLength, MinimumLength = ContactInformationConsts.MinVerificationSourceLength)]
    public string VerificationSource { get; set; }

    public bool OptedOut { get; set; }

    public DateTime OptedOutDtm { get; set; }

    [StringLength(ContactInformationConsts.MaxOptedOutNotesLength, MinimumLength = ContactInformationConsts.MinOptedOutNotesLength)]
    public string OptedOutNotes { get; set; }

    [StringLength(ContactInformationConsts.MaxNormalizedValueLength, MinimumLength = ContactInformationConsts.MinNormalizedValueLength)]
    public string NormalizedValue { get; set; }

    public Guid? ContactId { get; set; }

}