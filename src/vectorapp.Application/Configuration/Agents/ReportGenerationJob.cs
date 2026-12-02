using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.BackgroundJobs;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using vectorapp.Storage;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Arguments for the report generation background job
/// </summary>
public class ReportGenerationJobArgs
{
    public Guid DatasetId { get; set; }
    public byte[] CsvData { get; set; }
    public string CsvFileName { get; set; }
    public Dictionary<string, string> ContextArray { get; set; }
    public int? TenantId { get; set; }
    public List<string> ToEmails { get; set; } = new List<string>();
    public List<string> CcEmails { get; set; } = new List<string>();
    public List<string> BccEmails { get; set; } = new List<string>();
}

/// <summary>
/// Background job for asynchronous report generation
/// Handles CSV processing, AI-based report generation, PDF conversion, and email delivery
/// </summary>
public class ReportGenerationJob : BackgroundJob<ReportGenerationJobArgs>, ITransientDependency
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public ReportGenerationJob(
        IRepository<Dataset, Guid> datasetRepository,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _datasetRepository = datasetRepository;
        _unitOfWorkManager = unitOfWorkManager;
    }

    /// <summary>
    /// Executes the background job for report generation
    /// </summary>
    public override void Execute(ReportGenerationJobArgs args)
    {
        try
        {
            // Create a new UnitOfWork with the correct tenant context
            using (var uow = _unitOfWorkManager.Begin())
            {
                if (args.TenantId.HasValue)
                {
                    _unitOfWorkManager.Current.SetTenantId(args.TenantId);
                }

                Logger.Info($"ReportGenerationJob starting for dataset {args.DatasetId}, TenantId={args.TenantId}");
                Logger.Info($"Email recipients - TO: {args.ToEmails?.Count ?? 0}, CC: {args.CcEmails?.Count ?? 0}, BCC: {args.BccEmails?.Count ?? 0}");

                // Fetch the dataset with correct tenant context
                var dataset = _datasetRepository.FirstOrDefault(args.DatasetId);
                if (dataset == null)
                {
                    Logger.Error($"Dataset {args.DatasetId} not found for TenantId={args.TenantId}");
                    return;
                }

                Logger.Info($"Found dataset '{dataset.Name}' with AgentType '{dataset.AgentType}'");

                // Resolve the ReportAgentExecutor
                var reportExecutor = IocManager.Instance.Resolve<ReportAgentExecutor>();

                // Execute report generation synchronously
                // The ReportAgentExecutor handles all email sending internally
                var htmlReport = reportExecutor.GenerateReportAsync(
                    dataset,
                    args.CsvData,
                    args.ContextArray ?? new Dictionary<string, string>(),
                    args.ToEmails ?? new List<string>(),
                    args.CcEmails ?? new List<string>(),
                    args.BccEmails ?? new List<string>()
                ).ConfigureAwait(false).GetAwaiter().GetResult();

                uow.Complete();

                Logger.Info($"ReportGenerationJob completed successfully for dataset {args.DatasetId}");
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"ReportGenerationJob failed: {ex.Message}", ex);
            // Background job framework will handle retry logic based on configuration
            throw;
        }
    }
}
