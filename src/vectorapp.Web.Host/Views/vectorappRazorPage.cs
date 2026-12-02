using Abp.AspNetCore.Mvc.Views;

namespace vectorapp.Web.Views;

public abstract class vectorappRazorPage<TModel> : AbpRazorPage<TModel>
{
    protected vectorappRazorPage()
    {
        LocalizationSourceName = vectorappConsts.LocalizationSourceName;
    }
}

