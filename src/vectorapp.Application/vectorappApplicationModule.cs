using Abp.AutoMapper;
using Abp.Modules;
using Abp.Reflection.Extensions;
using vectorapp.Authorization;

namespace vectorapp;

/// <summary>
/// Application layer module of the application.
/// </summary>
[DependsOn(
    typeof(vectorappApplicationSharedModule),
    typeof(vectorappCoreModule)
    )]
public class vectorappApplicationModule : AbpModule
{
    public override void PreInitialize()
    {
        //Adding authorization providers
        Configuration.Authorization.Providers.Add<AppAuthorizationProvider>();

        //Adding custom AutoMapper configuration
        Configuration.Modules.AbpAutoMapper().Configurators.Add(CustomDtoMapper.CreateMappings);
    }

    public override void Initialize()
    {
        IocManager.RegisterAssemblyByConvention(typeof(vectorappApplicationModule).GetAssembly());
    }
}
