


using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditAssetRepoDto : EntityDto<Guid?>
{

		[StringLength(AssetRepoConsts.MaxNameLength, MinimumLength = AssetRepoConsts.MinNameLength)]
		public string Name { get; set; }
		
		
					public Guid? Document { get; set; }

					public string DocumentToken { get; set; }

		
		[StringLength(AssetRepoConsts.MaxContentTypeLength, MinimumLength = AssetRepoConsts.MinContentTypeLength)]
		public string ContentType { get; set; }
		
		
		[StringLength(AssetRepoConsts.MaxUrlLength, MinimumLength = AssetRepoConsts.MinUrlLength)]
		public string Url { get; set; }
		
		
		[StringLength(AssetRepoConsts.MaxDescriptionLength, MinimumLength = AssetRepoConsts.MinDescriptionLength)]
		public string Description { get; set; }
		
		
		[StringLength(AssetRepoConsts.MaxCategoryLength, MinimumLength = AssetRepoConsts.MinCategoryLength)]
		public string Category { get; set; }
		
		

}
