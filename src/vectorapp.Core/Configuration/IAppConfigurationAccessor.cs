using Microsoft.Extensions.Configuration;

namespace vectorapp.Configuration;

public interface IAppConfigurationAccessor
{
    IConfigurationRoot Configuration { get; }
}

