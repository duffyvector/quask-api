using Abp.Modules;
using Abp.Reflection.Extensions;

namespace vectorapp;

[DependsOn(typeof(vectorappCoreSharedModule))]
public class vectorappApplicationSharedModule : AbpModule
{
    public override void Initialize()
    {
        IocManager.RegisterAssemblyByConvention(typeof(vectorappApplicationSharedModule).GetAssembly());
    }
}

