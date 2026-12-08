using vectorapp.crm;



using System;
using Abp.Application.Services.Dto;

namespace vectorapp.crm.Dtos;

public class ContactAttachmentDto : EntityDto<Guid>
{
		public RelatedType RelatedType { get; set; }

		public Guid RelatedId { get; set; }

		public string Filename { get; set; }

		public string ContentType { get; set; }

		public string BlobUrl { get; set; }

		public long FileSize { get; set; }

		public string Description { get; set; }


					public Guid? File { get; set; }

					public string FileFileName { get; set; }

		public string Tags { get; set; }


		 public Guid? ContactId { get; set; }

		public DateTime CreationTime { get; set; }

}
