using Abp.Modules;
using vectorapp.Test.Base;

namespace vectorapp.Tests;

[DependsOn(typeof(vectorappTestBaseModule))]
public class vectorappTestModule : AbpModule
{

}
