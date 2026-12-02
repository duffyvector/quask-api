using System;

namespace vectorapp.crm.Dtos;

public class GetCommunicationComposerContextInput
{
    public Guid ContactId { get; set; }

    public string RelatedType { get; set; }

    public Guid RelatedId { get; set; }
}
