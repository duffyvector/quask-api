namespace vectorapp.Configuration.Dtos;

public class LookupListRemovedValueUsageDto
{
    public string Value { get; set; }

    public int UsageCount { get; set; }

    public bool IsInUse => UsageCount > 0;
}
