using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Product;

[Table("ProductCategories")]
public class ProductCategory : FullAuditedEntity<long> , IMayHaveTenant
{
			public int? TenantId { get; set; }
			

		[Required]
		[StringLength(ProductCategoryConsts.MaxNameLength, MinimumLength = ProductCategoryConsts.MinNameLength)]
		public virtual string Name { get; set; }
		
		[Required]
		[StringLength(ProductCategoryConsts.MaxCodeLength)]
		public virtual string Code { get; set; }
		
		public virtual long? ParentId { get; set; }
		

}
