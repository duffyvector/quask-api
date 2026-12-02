


using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Product.Dtos;

public class ProductCategoryDto : EntityDto<long>
{
		public string Name { get; set; }

		public string Code { get; set; }

		public long? ParentId { get; set; }



}
