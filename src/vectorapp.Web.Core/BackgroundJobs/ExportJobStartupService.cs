using System;
using System.Collections.Generic;
using System.Transactions;
using System.Threading;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Abp.MultiTenancy;
using Abp.Runtime.Session;
using Hangfire;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using vectorapp.Configuration;
using vectorapp.MultiTenancy;

namespace vectorapp.Web.BackgroundJobs;

/// <summary>
/// Loads all active ExportJobs from all tenants into Hangfire on application startup.
/// Jobs are registered with their defined schedules and will execute according to their CRON schedules.
/// Hangfire will automatically call ExecuteExportJobAsync at the scheduled times.
/// 
/// This service loops through each tenant's database to find all active export jobs.
/// </summary>
public class ExportJobStartupService : IHostedService, ITransientDependency
{
    private readonly IRepository<ExportJob, Guid> _exportJobRepository;
    private readonly IRepository<Tenant> _tenantRepository;
    private readonly IRecurringJobManager _recurringJobManager;
    private readonly ILogger<ExportJobStartupService> _logger;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IAbpSession _abpSession;

    public ExportJobStartupService(
        IRepository<ExportJob, Guid> exportJobRepository,
        IRepository<Tenant> tenantRepository,
        IRecurringJobManager recurringJobManager,
        ILogger<ExportJobStartupService> logger,
        IUnitOfWorkManager unitOfWorkManager,
        IAbpSession abpSession)
    {
        _exportJobRepository = exportJobRepository;
        _tenantRepository = tenantRepository;
        _recurringJobManager = recurringJobManager;
        _logger = logger;
        _unitOfWorkManager = unitOfWorkManager;
        _abpSession = abpSession;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Starting ExportJobStartupService - loading active export jobs from all tenants into Hangfire");
            await LoadActiveExportJobsAsync();
            _logger.LogInformation("ExportJobStartupService completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load export jobs on startup");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private async Task LoadActiveExportJobsAsync()
    {
        // First, load all tenants
        var tenants = new List<Tenant>();

        using (var unitOfWork = _unitOfWorkManager.Begin(new UnitOfWorkOptions { IsTransactional = false }))
        {
            using (_unitOfWorkManager.Current.DisableFilter(AbpDataFilters.MayHaveTenant))
            {
                tenants = await _tenantRepository.GetAllListAsync();
            }
        }

        _logger.LogInformation($"Found {tenants.Count} tenants");

        // Loop through each tenant and load their export jobs
        foreach (var tenant in tenants)
        {
            await LoadExportJobsForTenantAsync(tenant);
        }
    }

    private async Task LoadExportJobsForTenantAsync(Tenant tenant)
    {
        try
        {
            _logger.LogInformation($"Loading export jobs for tenant: {tenant.Name} (ID: {tenant.Id})");

            // Create a unit of work for this specific tenant
            using (var unitOfWork = _unitOfWorkManager.Begin(new UnitOfWorkOptions
            {
                IsTransactional = false,
                Scope = TransactionScopeOption.Suppress
            }))
            {
                // Set the current tenant so the repository queries the correct database
                using (_unitOfWorkManager.Current.SetTenantId(tenant.Id))
                {
                    var activeJobs = await _exportJobRepository.GetAllListAsync(j => j.IsActive);

                    _logger.LogInformation($"  Found {activeJobs.Count} active export jobs for tenant '{tenant.Name}'");

                    foreach (var job in activeJobs)
                    {
                        try
                        {
                            RegisterRecurringJob(job, tenant);
                            _logger.LogInformation($"  ? Registered export job: '{job.Name}' (ID: {job.Id}, Schedule: {job.Schedule}, Tenant: {tenant.Name})");
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"  Failed to register export job '{job.Name}' (ID: {job.Id}) for tenant '{tenant.Name}'");
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to load export jobs for tenant '{tenant.Name}' (ID: {tenant.Id})");
        }
    }

    private void RegisterRecurringJob(ExportJob exportJob, Tenant tenant)
    {
        var jobId = $"ExportJob_{tenant.Id}_{exportJob.Id}";

        _recurringJobManager.AddOrUpdate<IExportJobsAppService>(
            jobId,
            service => service.ExecuteExportJobAsync(exportJob.Id),
            exportJob.Schedule,
            new RecurringJobOptions
            {
                TimeZone = TimeZoneInfo.Utc,
                MisfireHandling = MisfireHandlingMode.Relaxed
            }
        );
    }
}
