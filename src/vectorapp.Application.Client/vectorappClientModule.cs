using Abp.Modules;
using Abp.Reflection.Extensions;

namespace vectorapp;

public class vectorappClientModule : AbpModule
{
    public override void Initialize()
    {
        IocManager.RegisterAssemblyByConvention(typeof(vectorappClientModule).GetAssembly());
    }
}

