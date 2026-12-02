using System;

namespace vectorapp.ReferenceData.Dtos;

public class ReferenceDataVersionDto
{
    public long Version { get; set; }

    public DateTime GeneratedAtUtc { get; set; }
}
