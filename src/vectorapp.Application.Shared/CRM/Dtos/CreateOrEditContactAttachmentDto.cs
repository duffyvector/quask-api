using vectorapp.crm;



using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class CreateOrEditContactAttachmentDto : EntityDto<Guid?>
{

		[Required]
		public RelatedType RelatedType { get; set; }
		
		
		public Guid RelatedId { get; set; }
		
		
		[StringLength(ContactAttachmentConsts.MaxContentTypeLength, MinimumLength = ContactAttachmentConsts.MinContentTypeLength)]
		public string ContentType { get; set; }
		
		
		[StringLength(ContactAttachmentConsts.MaxFilenameLength, MinimumLength = ContactAttachmentConsts.MinFilenameLength)]
		public string Filename { get; set; }
		
		
		[StringLength(ContactAttachmentConsts.MaxBlobUrlLength, MinimumLength = ContactAttachmentConsts.MinBlobUrlLength)]
		public string BlobUrl { get; set; }
		
		
		[StringLength(ContactAttachmentConsts.MaxDescriptionLength, MinimumLength = ContactAttachmentConsts.MinDescriptionLength)]
		public string Description { get; set; }
		
		
		public long FileSize { get; set; }
		
		
					public Guid? File { get; set; }

					public string FileToken { get; set; }

		
		[StringLength(ContactAttachmentConsts.MaxTagsLength, MinimumLength = ContactAttachmentConsts.MinTagsLength)]
		public string Tags { get; set; }
		
		
		 public Guid? ContactId { get; set; }
		 
		 
}
