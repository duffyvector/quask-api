using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using vectorapp.crm;

namespace vectorapp.crm.Dtos;

public class CreateContactAttachmentsBatchInput
{
    [Required]
    public Guid ContactId { get; set; }

    [Required]
    public RelatedType RelatedType { get; set; }

    public Guid? RelatedId { get; set; }

    [StringLength(ContactAttachmentConsts.MaxDescriptionLength, MinimumLength = ContactAttachmentConsts.MinDescriptionLength)]
    public string Description { get; set; }

    [StringLength(ContactAttachmentConsts.MaxTagsLength, MinimumLength = ContactAttachmentConsts.MinTagsLength)]
    public string Tags { get; set; }

    [Required]
    public List<string> FileTokens { get; set; } = new();
}
