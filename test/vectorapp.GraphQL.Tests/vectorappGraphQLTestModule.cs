using Abp.Modules;
using Abp.Reflection.Extensions;
using Castle.Windsor.MsDependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using vectorapp.Configure;
using vectorapp.Startup;
using vectorapp.Test.Base;

namespace vectorapp.GraphQL.Tests;

[DependsOn(
    typeof(vectorappGraphQLModule),
    typeof(vectorappTestBaseModule))]
public class vectorappGraphQLTestModule : AbpModule
{
    public override void PreInitialize()
    {
        IServiceCollection services = new ServiceCollection();

        services.AddAndConfigureGraphQL();

        WindsorRegistrationHelper.CreateServiceProvider(IocManager.IocContainer, services);
    }

    public override void Initialize()
    {
        IocManager.RegisterAssemblyByConvention(typeof(vectorappGraphQLTestModule).GetAssembly());
    }
}