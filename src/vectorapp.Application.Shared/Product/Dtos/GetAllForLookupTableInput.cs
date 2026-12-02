using Abp.Application.Services.Dto;

namespace vectorapp.Product.Dtos;

public abstract class GetAllForLookupTableInputBase : PagedAndSortedResultRequestDto
{
      public string Filter { get; set; }
      public string ParentId { get; set; }
}
