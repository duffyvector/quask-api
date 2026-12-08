using vectorapp.Configuration;
using vectorapp.crm;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("Prompts")]
public class Prompt : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    public virtual string UserPrompt { get; set; }

    public virtual string Command { get; set; }

    public virtual string ResultSet { get; set; }

    public virtual Guid? DatasetId { get; set; }

    [ForeignKey("DatasetId")]
    public Dataset DatasetFk { get; set; }

    public virtual Guid? ContactId { get; set; }

    [ForeignKey("ContactId")]
    public Contact ContactFk { get; set; }

    /// <summary>
    /// JSON array of images provided with this prompt.
    /// </summary>
    public virtual string ProvidedImagesJson { get; set; }

}