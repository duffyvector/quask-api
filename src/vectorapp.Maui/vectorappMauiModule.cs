using Abp.AutoMapper;
using Abp.Configuration.Startup;
using Abp.Modules;
using Abp.Reflection.Extensions;
using vectorapp.ApiClient;
using vectorapp.Maui.Core;

namespace vectorapp.Maui;

[DependsOn(typeof(vectorappClientModule), typeof(AbpAutoMapperModule))]
public class vectorappMauiModule : AbpModule
{
    public override void PreInitialize()
    {
        Configuration.Localization.IsEnabled = false;
        Configuration.BackgroundJobs.IsJobExecutionEnabled = false;

        Configuration.ReplaceService<IApplicationContext, MauiApplicationContext>();
    }

    public override void Initialize()
    {
        IocManager.RegisterAssemblyByConvention(typeof(vectorappMauiModule).GetAssembly());
    }
}