using vectorapp.crm;
using vectorapp.crm.Dtos;
using Riok.Mapperly.Abstractions;

namespace vectorapp.Mappers;

[Mapper]
public partial class CreateOrEditContactAttachmentDtoToContactAttachmentMapper : MapperBase<CreateOrEditContactAttachmentDto, ContactAttachment>
{
    public override partial ContactAttachment Map(CreateOrEditContactAttachmentDto source);
    public override partial void Map(CreateOrEditContactAttachmentDto source, ContactAttachment destination);
}

[Mapper]
public partial class ContactAttachmentToCreateOrEditContactAttachmentDtoMapper : MapperBase<ContactAttachment, CreateOrEditContactAttachmentDto>
{
    public override partial CreateOrEditContactAttachmentDto Map(ContactAttachment source);
    public override partial void Map(ContactAttachment source, CreateOrEditContactAttachmentDto destination);
}

[Mapper]
public partial class ContactAttachmentToContactAttachmentDtoMapper : MapperBase<ContactAttachment, ContactAttachmentDto>
{
    public override partial ContactAttachmentDto Map(ContactAttachment source);
    public override partial void Map(ContactAttachment source, ContactAttachmentDto destination);
}

