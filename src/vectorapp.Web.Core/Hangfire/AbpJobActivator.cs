using System;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;

namespace vectorapp.Web.Hangfire;

/// <summary>
/// Custom Hangfire job activator that uses ASP.NET Core's dependency injection
/// to resolve job instances, allowing them to use constructor injection.
/// </summary>
public class AbpJobActivator : JobActivator
{
    private readonly IServiceProvider _serviceProvider;

    public AbpJobActivator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    }

    public override object ActivateJob(Type jobType)
    {
        try
        {
            return _serviceProvider.GetRequiredService(jobType);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Could not activate job of type {jobType.FullName}. Make sure it's registered in the dependency injection container.",
                ex);
        }
    }
}
