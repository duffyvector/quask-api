using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Product.Dtos;

public class GetAllProductCategoriesInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

		public string NameFilter { get; set; }

		public string CodeFilter { get; set; }

public long? MaxParentIdFilter { get; set; }
								 public long? MinParentIdFilter { get; set; }
						

}
