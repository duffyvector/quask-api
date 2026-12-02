using System.Collections.Generic;

namespace vectorapp.Configuration.Dtos;

public class GetLookupListRemovedValuesUsageOutput
{
    public List<LookupListRemovedValueUsageDto> Values { get; set; } = new();

    public bool HasInUseValues { get; set; }

    public string Message { get; set; }
}
