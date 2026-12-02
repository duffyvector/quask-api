using Abp.Domain.Services;

namespace vectorapp;

public abstract class vectorappDomainServiceBase : DomainService
{
    /* Add your common members for all your domain services. */

    protected vectorappDomainServiceBase()
    {
        LocalizationSourceName = vectorappConsts.LocalizationSourceName;
    }
}

