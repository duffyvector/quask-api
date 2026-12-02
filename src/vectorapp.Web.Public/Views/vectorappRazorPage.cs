using Abp.AspNetCore.Mvc.Views;
using Abp.Runtime.Session;
using Microsoft.AspNetCore.Mvc.Razor.Internal;

namespace vectorapp.Web.Public.Views;

public abstract class vectorappRazorPage<TModel> : AbpRazorPage<TModel>
{
    [RazorInject]
    public IAbpSession AbpSession { get; set; }

    protected vectorappRazorPage()
    {
        LocalizationSourceName = vectorappConsts.LocalizationSourceName;
    }
}

