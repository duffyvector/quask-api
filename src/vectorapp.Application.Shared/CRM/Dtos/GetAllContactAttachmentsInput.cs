using Abp.Application.Services.Dto;
using System;

namespace vectorapp.crm.Dtos;

public class GetAllContactAttachmentsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

		public int? RelatedTypeFilter { get; set; }

		public Guid? RelatedIdFilter { get; set; }

		public string ContentTypeFilter { get; set; }

		public string FilenameFilter { get; set; }

		public string BlobUrlFilter { get; set; }

		public string DescriptionFilter { get; set; }


		 public string ContactLastNameFilter { get; set; }

		 public Guid? ContactIdFilter { get; set; }

		 public string TagsFilter { get; set; }

		 public DateTime? MinCreationTimeFilter { get; set; }

		 public DateTime? MaxCreationTimeFilter { get; set; }
}
