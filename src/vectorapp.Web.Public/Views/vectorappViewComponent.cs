using Abp.AspNetCore.Mvc.ViewComponents;

namespace vectorapp.Web.Public.Views;

public abstract class vectorappViewComponent : AbpViewComponent
{
    protected vectorappViewComponent()
    {
        LocalizationSourceName = vectorappConsts.LocalizationSourceName;
    }
}

