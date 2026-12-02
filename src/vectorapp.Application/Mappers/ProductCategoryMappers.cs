using vectorapp.Product;
using vectorapp.Product.Dtos;
using Riok.Mapperly.Abstractions;

namespace vectorapp.Mappers;

[Mapper]
public partial class CreateOrEditProductCategoryDtoToProductCategoryMapper : MapperBase<CreateOrEditProductCategoryDto, ProductCategory>
{
    public override partial ProductCategory Map(CreateOrEditProductCategoryDto source);
    public override partial void Map(CreateOrEditProductCategoryDto source, ProductCategory destination);
}

[Mapper]
public partial class ProductCategoryToCreateOrEditProductCategoryDtoMapper : MapperBase<ProductCategory, CreateOrEditProductCategoryDto>
{
    public override partial CreateOrEditProductCategoryDto Map(ProductCategory source);
    public override partial void Map(ProductCategory source, CreateOrEditProductCategoryDto destination);
}

