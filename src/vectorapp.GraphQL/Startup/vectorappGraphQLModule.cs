using Abp.AutoMapper;
using Abp.Modules;
using Abp.Reflection.Extensions;

namespace vectorapp.Startup;

[DependsOn(typeof(vectorappCoreModule))]
public class vectorappGraphQLModule : AbpModule
{
    public override void Initialize()
    {
        IocManager.RegisterAssemblyByConvention(typeof(vectorappGraphQLModule).GetAssembly());
    }

    public override void PreInitialize()
    {
        base.PreInitialize();

        //Adding custom AutoMapper configuration
        Configuration.Modules.AbpAutoMapper().Configurators.Add(CustomDtoMapper.CreateMappings);
    }
}

