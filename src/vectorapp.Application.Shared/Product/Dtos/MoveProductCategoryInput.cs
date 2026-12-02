using Abp.Application.Services.Dto;

namespace vectorapp.Product.Dtos;

public class MoveProductCategoryInput : EntityDto<long>
{
    public long? NewParentId { get; set; }
}
