


using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Product.Dtos;

public class CreateOrEditProductCategoryDto : EntityDto<long?>
{

		[Required]
		[StringLength(ProductCategoryConsts.MaxNameLength, MinimumLength = ProductCategoryConsts.MinNameLength)]
		public string Name { get; set; }
		
		
		public long? ParentId { get; set; }
		
		

}
