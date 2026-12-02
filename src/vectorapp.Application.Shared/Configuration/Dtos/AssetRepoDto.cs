


using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class AssetRepoDto : EntityDto<Guid>
{
		public string Name { get; set; }

		public string ContentType { get; set; }

		public string Url { get; set; }

		public string Description { get; set; }

		public string Category { get; set; }



}
