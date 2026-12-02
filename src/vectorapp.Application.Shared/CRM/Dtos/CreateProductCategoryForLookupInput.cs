using System;
using System.ComponentModel.DataAnnotations;
using vectorapp.Product; // replace with the actual namespace that contains ProductCategoryConsts

namespace vectorapp.crm.Dtos;

public class CreateProductCategoryForLookupInput
{

		[Required]
		[StringLength(ProductCategoryConsts.MaxNameLength, MinimumLength = ProductCategoryConsts.MinNameLength)]
		public string Name { get; set; }

		
		[Required]
		[StringLength(ProductCategoryConsts.MaxCodeLength)]
		public string Code { get; set; }

		
		public long ParentId { get; set; }

		
}
