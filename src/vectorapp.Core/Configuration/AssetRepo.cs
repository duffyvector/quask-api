using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("AssetRepos")]
public class AssetRepo : FullAuditedEntity<Guid> , IMayHaveTenant
{
			public int? TenantId { get; set; }
			

		[StringLength(AssetRepoConsts.MaxNameLength, MinimumLength = AssetRepoConsts.MinNameLength)]
		public virtual string Name { get; set; }
		//File
					
		[Required]
		public virtual Guid? Document { get; set; } //File, (BinaryObjectId)
		
		[StringLength(AssetRepoConsts.MaxContentTypeLength, MinimumLength = AssetRepoConsts.MinContentTypeLength)]
		public virtual string ContentType { get; set; }
		
		[StringLength(AssetRepoConsts.MaxUrlLength, MinimumLength = AssetRepoConsts.MinUrlLength)]
		public virtual string Url { get; set; }
		
		[StringLength(AssetRepoConsts.MaxDescriptionLength, MinimumLength = AssetRepoConsts.MinDescriptionLength)]
		public virtual string Description { get; set; }
		
		[StringLength(AssetRepoConsts.MaxCategoryLength, MinimumLength = AssetRepoConsts.MinCategoryLength)]
		public virtual string Category { get; set; }
		

}
