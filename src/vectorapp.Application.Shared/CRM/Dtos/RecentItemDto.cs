using System;

namespace vectorapp.crm.Dtos;

public class RecentItemDto
{
    public string EntityType { get; set; }

    public Guid EntityId { get; set; }

    public string Label { get; set; }

    public Guid? RelatedEntityId { get; set; }

    public DateTime LastOpenedUtc { get; set; }
}
