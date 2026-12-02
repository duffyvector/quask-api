using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllAssetReposInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

		public string NameFilter { get; set; }

		public string ContentTypeFilter { get; set; }

		public string UrlFilter { get; set; }

		public string DescriptionFilter { get; set; }

		public string CategoryFilter { get; set; }



}
