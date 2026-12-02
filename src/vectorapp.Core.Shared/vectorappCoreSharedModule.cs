using Abp.Modules;
using Abp.Reflection.Extensions;

namespace vectorapp;

public class vectorappCoreSharedModule : AbpModule
{
    public override void Initialize()
    {
        IocManager.RegisterAssemblyByConvention(typeof(vectorappCoreSharedModule).GetAssembly());
    }
}

