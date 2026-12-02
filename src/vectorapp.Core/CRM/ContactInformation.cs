using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.crm;

[Table("ContactInformations")]
[Audited]
public class ContactInformation : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(ContactInformationConsts.MaxTypeLength, MinimumLength = ContactInformationConsts.MinTypeLength)]
    public virtual string Type { get; set; }

    [StringLength(ContactInformationConsts.MaxValueLength, MinimumLength = ContactInformationConsts.MinValueLength)]
    public virtual string Value { get; set; }

    [StringLength(ContactInformationConsts.MaxLabelLength, MinimumLength = ContactInformationConsts.MinLabelLength)]
    public virtual string Label { get; set; }

    public virtual bool IsActive { get; set; }

    public virtual bool IsPrimary { get; set; }

    public virtual DateTime VerificationDtm { get; set; }

    [StringLength(ContactInformationConsts.MaxVerificationStatusLength, MinimumLength = ContactInformationConsts.MinVerificationStatusLength)]
    public virtual string VerificationStatus { get; set; }

    [StringLength(ContactInformationConsts.MaxVerificationSourceLength, MinimumLength = ContactInformationConsts.MinVerificationSourceLength)]
    public virtual string VerificationSource { get; set; }

    public virtual bool OptedOut { get; set; }

    public virtual DateTime OptedOutDtm { get; set; }

    [StringLength(ContactInformationConsts.MaxOptedOutNotesLength, MinimumLength = ContactInformationConsts.MinOptedOutNotesLength)]
    public virtual string OptedOutNotes { get; set; }

    [StringLength(ContactInformationConsts.MaxNormalizedValueLength, MinimumLength = ContactInformationConsts.MinNormalizedValueLength)]
    public virtual string NormalizedValue { get; set; }

    public virtual Guid? ContactId { get; set; }

    [ForeignKey("ContactId")]
    public Contact ContactFk { get; set; }

}