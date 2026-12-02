using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.crm;

[Table("CommunicationThreads")]
public class CommunicationThread : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(CommunicationThreadConsts.MaxContactPhoneNumberLength, MinimumLength = CommunicationThreadConsts.MinContactPhoneNumberLength)]
    public virtual string ContactPhoneNumber { get; set; }

    public virtual DateTime LastMessageDtm { get; set; }

    public virtual Guid? MessageTemplateId { get; set; }

    [ForeignKey("MessageTemplateId")]
    public MessageTemplate MessageTemplateFk { get; set; }

    public virtual Guid? ContactId { get; set; }

    [ForeignKey("ContactId")]
    public Contact ContactFk { get; set; }

    public virtual Guid? ContactInformationId { get; set; }

    [ForeignKey("ContactInformationId")]
    public ContactInformation ContactInformationFk { get; set; }

}