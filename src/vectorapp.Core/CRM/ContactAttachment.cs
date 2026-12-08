using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.crm;

[Table("ContactAttachments")]
    [Audited]
public class ContactAttachment : FullAuditedEntity<Guid> , IMayHaveTenant
{
			public int? TenantId { get; set; }
			

		[Required]
		public virtual RelatedType RelatedType { get; set; }
		
		public virtual Guid RelatedId { get; set; }
		
		[Required]
		[StringLength(ContactAttachmentConsts.MaxContentTypeLength, MinimumLength = ContactAttachmentConsts.MinContentTypeLength)]
		public virtual string ContentType { get; set; }
		
		[Required]
		[StringLength(ContactAttachmentConsts.MaxFilenameLength, MinimumLength = ContactAttachmentConsts.MinFilenameLength)]
		public virtual string Filename { get; set; }
		
		[Required]
		[StringLength(ContactAttachmentConsts.MaxBlobUrlLength, MinimumLength = ContactAttachmentConsts.MinBlobUrlLength)]
		public virtual string BlobUrl { get; set; }
		
		[StringLength(ContactAttachmentConsts.MaxDescriptionLength, MinimumLength = ContactAttachmentConsts.MinDescriptionLength)]
		public virtual string Description { get; set; }
		
		[Required]
		public virtual long FileSize { get; set; }
		//File
					
		public virtual Guid? File { get; set; } //File, (BinaryObjectId)
		
		[StringLength(ContactAttachmentConsts.MaxTagsLength, MinimumLength = ContactAttachmentConsts.MinTagsLength)]
		public virtual string Tags { get; set; }
		

								public virtual Guid? ContactId { get; set; }
								
								[ForeignKey("ContactId")]
								public Contact ContactFk { get; set; }
							
}
