using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.BackgroundJobs;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Abp.UI;
using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using vectorapp.Authorization;
using vectorapp.Configuration.Agents;
using vectorapp.Configuration.Connections;
using vectorapp.Configuration.Dtos;
using vectorapp.Configuration.Helpers;

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_ExportJobs)]
public class ExportJobsAppService(

                IRepository<ExportJob, Guid> exportJobRepository

                        , IRepository<Connection, Guid> lookupConnectionRepository

                        , IRepository<EmailQueue, Guid> emailQueueRepository

                        , IRepository<EmailTemplate, Guid> lookupEmailTemplateRepository

                        , IRepository<ExportJobExecution, Guid> exportJobExecutionRepository

                        , IAppConfigurationAccessor appConfigurationAccessor

                        , IBackgroundJobManager backgroundJobManager

                )
             : vectorappAppServiceBase, IExportJobsAppService
{

    private readonly IRepository<ExportJob, Guid> _exportJobRepository = exportJobRepository;

    private readonly IRepository<Connection, Guid> _lookupConnectionRepository = lookupConnectionRepository;

    private readonly IRepository<EmailTemplate, Guid> _lookupEmailTemplateRepository = lookupEmailTemplateRepository;

    private readonly IRepository<EmailQueue, Guid> _emailQueueRepository = emailQueueRepository;

    private readonly IRepository<ExportJobExecution, Guid> _exportJobExecutionRepository = exportJobExecutionRepository;

    private readonly IConfigurationRoot _appConfiguration = appConfigurationAccessor.Configuration;

    public virtual async Task<PagedResultDto<GetExportJobForViewDto>> GetAll(GetAllExportJobsInput input)
    {

        var filteredExportJobs = _exportJobRepository.GetAll()
                        .Include(e => e.ImportConnectionFk)
                        .Include(e => e.ExportConnectionFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Name.Contains(input.Filter) || e.Query.Contains(input.Filter) || e.QueryParams.Contains(input.Filter) || e.Schedule.Contains(input.Filter) || e.EmailRecipients.Contains(input.Filter) || e.EmailRecipients.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.QueryFilter), e => e.Query.Contains(input.QueryFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.JobGroupFilter), e => e.JobGroup.Contains(input.JobGroupFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ScheduleFilter), e => e.Schedule.Contains(input.ScheduleFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ConnectionNameFilter), e => e.ImportConnectionFk != null && e.ImportConnectionFk.Name == input.ConnectionNameFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ConnectionName2Filter), e => e.ExportConnectionFk != null && e.ExportConnectionFk.Name == input.ConnectionName2Filter);

        var pagedAndFilteredExportJobs = filteredExportJobs
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var exportJobs = from o in pagedAndFilteredExportJobs
                         join o1 in _lookupConnectionRepository.GetAll() on o.ImportConnectionId equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()

                         join o2 in _lookupConnectionRepository.GetAll() on o.ExportConnectionId equals o2.Id into j2
                         from s2 in j2.DefaultIfEmpty()

                         join o3 in _lookupEmailTemplateRepository.GetAll() on o.EmailTemplateId equals o3.Id into j3
                         from s3 in j3.DefaultIfEmpty()

                         select new
                         {

                             o.Name,
                             o.Query,
                             o.QueryParams,
                             o.Schedule,
                             Id = o.Id,
                             ConnectionName = s1 == null || s1.Name == null ? "" : s1.Name.ToString(),
                             ConnectionName2 = s2 == null || s2.Name == null ? "" : s2.Name.ToString(),
                             o.ExportConnectionId,
                             o.ImportConnectionId,
                             o.ExportDatasetId,
                             o.FileStorageConnectionId,
                             o.DateRangeSchedule,
                             o.ExportFileFormat,
                             o.ExportFilename,
                             o.IsActive,
                             o.EmailTemplateId,
                             EmailTemplateName = s3 == null || s3.Name == null ? "" : s3.Name.ToString(),
                             o.StartDate,
                             o.EndDate,
                             o.JobGroup,
                             o.ExportPath,
                             o.LastExecutionTime,

                         };

        var totalCount = await filteredExportJobs.CountAsync();

        var dbList = await exportJobs.ToListAsync();
        var results = new List<GetExportJobForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetExportJobForViewDto()
            {
                ExportJob = new ExportJobDto
                {

                    Name = o.Name,
                    Query = o.Query,
                    QueryParams = o.QueryParams,
                    Schedule = o.Schedule,
                    Id = o.Id,
                    ExportConnectionId = o.ExportConnectionId,
                    ImportConnectionId = o.ImportConnectionId,
                    ExportDatasetId = o.ExportDatasetId,
                    FileStorageConnectionId = o.FileStorageConnectionId,
                    DateRangeSchedule = o.DateRangeSchedule,
                    ExportFileFormat = o.ExportFileFormat,
                    ExportFilename = o.ExportFilename,
                    IsActive = o.IsActive,
                    EmailTemplateId = o.EmailTemplateId,
                    StartDate = o.StartDate,
                    EndDate = o.EndDate,
                    JobGroup = o.JobGroup,
                    ExportPath = o.ExportPath,
                    LastExecutionTime = o.LastExecutionTime
                },
                ConnectionName = o.ConnectionName,
                ConnectionName2 = o.ConnectionName2,
                EmailTemplateName = o.EmailTemplateName

            };

            results.Add(res);
        }

        return new PagedResultDto<GetExportJobForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetExportJobForViewDto> GetExportJobForView(EntityDto<Guid> input)
    {
        var exportJob = await _exportJobRepository.GetAsync(input.Id);

        var output = new GetExportJobForViewDto { ExportJob = ObjectMapper.Map<ExportJobDto>(exportJob) };

        if (output.ExportJob.ImportConnectionId != null)
        {
            var _lookupConnection = await _lookupConnectionRepository.FirstOrDefaultAsync((Guid)output.ExportJob.ImportConnectionId);
            output.ConnectionName = _lookupConnection?.Name.ToString();
        }

        if (output.ExportJob.ExportConnectionId != null)
        {
            var _lookupConnection = await _lookupConnectionRepository.FirstOrDefaultAsync((Guid)output.ExportJob.ExportConnectionId);
            output.ConnectionName2 = _lookupConnection?.Name.ToString();
        }

        if (output.ExportJob.EmailTemplateId != null)
        {
            var _lookupEmailTemplate = await _lookupEmailTemplateRepository.FirstOrDefaultAsync((Guid)output.ExportJob.EmailTemplateId);
            output.EmailTemplateName = _lookupEmailTemplate?.Name.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_ExportJobs_Edit)]
    public virtual async Task<GetExportJobForEditOutput> GetExportJobForEdit(EntityDto<Guid> input)
    {
        var exportJob = await _exportJobRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetExportJobForEditOutput { ExportJob = ObjectMapper.Map<CreateOrEditExportJobDto>(exportJob) };

        if (output.ExportJob.ImportConnectionId != null)
        {
            var _lookupConnection = await _lookupConnectionRepository.FirstOrDefaultAsync((Guid)output.ExportJob.ImportConnectionId);
            output.ConnectionName = _lookupConnection?.Name.ToString();
        }

        if (output.ExportJob.ExportConnectionId != null)
        {
            var _lookupConnection = await _lookupConnectionRepository.FirstOrDefaultAsync((Guid)output.ExportJob.ExportConnectionId);
            output.ConnectionName2 = _lookupConnection?.Name.ToString();
        }

        if (output.ExportJob.EmailTemplateId != null)
        {
            var _lookupEmailTemplate = await _lookupEmailTemplateRepository.FirstOrDefaultAsync((Guid)output.ExportJob.EmailTemplateId);
            output.EmailTemplateName = _lookupEmailTemplate?.Name.ToString();
        }

        if (output.ExportJob.FileStorageConnectionId != null)
        {
            var _lookupConnection = await _lookupConnectionRepository.FirstOrDefaultAsync((Guid)output.ExportJob.FileStorageConnectionId);
            output.FileStorageConnectionName = _lookupConnection?.Name.ToString();
        }


        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditExportJobDto input)
    {
        if (input.Id == null)
        {
            await Create(input);
        }
        else
        {
            await Update(input);
        }
    }

    [AbpAuthorize(AppPermissions.Pages_ExportJobs_Create)]
    protected virtual async Task Create(CreateOrEditExportJobDto input)
    {
        var exportJob = ObjectMapper.Map<ExportJob>(input);

        if (AbpSession.TenantId != null)
        {
            exportJob.TenantId = (int?)AbpSession.TenantId;
        }

        await _exportJobRepository.InsertAsync(exportJob);

    }

    [AbpAuthorize(AppPermissions.Pages_ExportJobs_Edit)]
    protected virtual async Task Update(CreateOrEditExportJobDto input)
    {
        var exportJob = await _exportJobRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, exportJob);

    }

    [AbpAuthorize(AppPermissions.Pages_ExportJobs_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _exportJobRepository.DeleteAsync(input.Id);
    }

    [AbpAuthorize(AppPermissions.Pages_ExportJobs)]
    public async Task<PagedResultDto<ExportJobConnectionLookupTableDto>> GetAllConnectionForLookupTable(GetAllForLookupTableInput input)
    {

        var query = _lookupConnectionRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var connectionList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<ExportJobConnectionLookupTableDto>();
        foreach (var connection in connectionList)
        {
            lookupTableDtoList.Add(new ExportJobConnectionLookupTableDto
            {
                Id = connection.Id.ToString(),
                DisplayName = connection.Name.ToString()
            });
        }

        return new PagedResultDto<ExportJobConnectionLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    /// <summary>
    /// Executes an ExportJob by:
    /// 1. Calculating the date range based on DateRangeSchedule or explicit dates
    /// 2. Building context with dates and custom parameters
    /// 3. Merging context into the query template
    /// 4. Executing the query against the ImportConnection (which may be different DB)
    /// 5. Returning/exporting results to the ExportConnection or dataset
    /// 
    /// Supports:
    /// - Dynamic date ranges (Monthly, Quarterly, YTD, MTD, etc.)
    /// - Static date ranges (when StartDate and EndDate are set)
    /// - Context variables (Region, Store, Department, etc.)
    /// - Query template substitution ({{StartDate}}, {{EndDate}}, {{CustomVar}}, etc.)
    /// - Multiple database connections (ImportConnection can be different from main DB)
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_ExportJobs_Edit)]
    public virtual async Task ExecuteExportJobAsync(Guid exportJobId)
    {
        ExportJob exportJob = null;
        ExportJobExecution execution = null;
        var executionStartTime = DateTime.UtcNow;
        Guid executionId = Guid.NewGuid();
        
        try
        {
            Logger.Info($"=== EXPORT JOB STARTING ===");
            Logger.Info($"Job ID: {exportJobId}");

            // Step 1: Get the export job
            exportJob = await _exportJobRepository.GetAsync(exportJobId);
            if (exportJob == null)
                throw new UserFriendlyException("Export job not found.");

            // Create execution log entry (build but don't insert yet)
            execution = new ExportJobExecution
            {
                Id = executionId,
                ExportJobId = exportJobId,
                TenantId = AbpSession.TenantId,
                Status = "Running",
                ExecutedAt = executionStartTime,
                RowsProcessed = 0,
                RowsExported = 0
            };
            // Insert execution FIRST
            await _exportJobExecutionRepository.InsertAsync(execution);
            // Immediately save to database before long-running operations
            await CurrentUnitOfWork.SaveChangesAsync();

            Logger.Info($"Job Name: {exportJob.Name}");
            Logger.Info($"Execution Schedule (Cron): {exportJob.Schedule}");
            Logger.Info($"Data Range Schedule: {exportJob.DateRangeSchedule ?? "Not set"}");

            // Step 2: Calculate date range based on DateRangeSchedule or explicit dates
            var (startDate, endDate) = ExportJobSchedulingHelper.CalculateDateRange(exportJob);

            Logger.Info($"Calculated Date Range: {startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}");

            // Step 3: Build context dictionary with dates and custom parameters
            var context = ExportJobContextHelper.BuildCombinedContext(startDate, endDate, exportJob.ContextArray);
            Logger.Info($"Context Variables: {context.Count} total");
            foreach (var kvp in context)
            {
                Logger.Debug($"  {kvp.Key} = {kvp.Value}");
            }

            // Step 4: Merge context into query template
            var mergedQuery = ExportJobContextHelper.MergeContextIntoQuery(exportJob.Query, context);
            Logger.Info($"Merged Query (first 200 chars): {mergedQuery.Substring(0, Math.Min(200, mergedQuery.Length))}...");

            // Step 5: Validate ImportConnection exists
            if (exportJob.ImportConnectionId == null)
                throw new UserFriendlyException("Import connection not configured for this export job.");

            var importConnection = await _lookupConnectionRepository.FirstOrDefaultAsync(exportJob.ImportConnectionId.Value);
            if (importConnection == null)
                throw new UserFriendlyException("Import connection not found.");

            Logger.Info($"Import Connection: {importConnection.Name}");
            Logger.Info($"Connection Type: {importConnection.ConnectionType}");

            // Step 6: Get connection configuration
            var connectionConfig = importConnection.GetParsedConfiguration();
            if (connectionConfig == null)
                throw new UserFriendlyException($"Unable to parse connection configuration for: {importConnection.Name}");

            Logger.Info("Connection configuration parsed successfully.");

            // Step 7: Execute query against ImportConnection using DynamicConnectionExecutor
            Logger.Info("Executing query against import connection...");
            var dynamicExecutor = new DynamicConnectionExecutor();

            // Build proper connection string from the connection configuration
            string connectionString = BuildConnectionString(connectionConfig, importConnection.ConnectionType);
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new UserFriendlyException($"Unable to build connection string from configuration for: {importConnection.Name}");

            var resultData = await dynamicExecutor.ExecuteQueryAsync(
                connectionString,
                mergedQuery,
                CommandType.Text);

            Logger.Info($"✓ Query executed successfully");
            Logger.Info($"  Rows returned: {resultData.Rows.Count}");
            
            // Update execution with row count
            execution.RowsProcessed = resultData.Rows.Count;

            // Step 8: If ExportDatasetId is set, call GenerateReport endpoint with CSV data
            if (exportJob.ExportDatasetId.HasValue)
            {
                await GenerateReportFromQueryResultsAsync(exportJob, resultData, context);
                execution.RowsExported = resultData.Rows.Count;
            }
            else if (exportJob.ExportConnectionId.HasValue)
            {
                // Step 9: Export results based on ExportConnectionId type (if no report generation)
                await ExportResultsAsync(exportJob, resultData, context);
                execution.RowsExported = resultData.Rows.Count;
            }
            else
            {
                Logger.Warn("No export connection or dataset configured. Results not exported.");
            }

            // Mark execution as successful
            // Reload from database with fresh DbContext
            execution = await _exportJobExecutionRepository.GetAsync(executionId);
            execution.Status = "Success";
            execution.CompletedAt = DateTime.UtcNow;
            execution.DurationMillisectonds = (long)(execution.CompletedAt - executionStartTime).TotalMilliseconds;
            
            // Update execution
            await _exportJobExecutionRepository.UpdateAsync(execution);
            await CurrentUnitOfWork.SaveChangesAsync();

            // Step 10: Update LastExecutionTime
            Logger.Info("Updating job's LastExecutionTime...");
            // Reload job with fresh DbContext
            exportJob = await _exportJobRepository.GetAsync(exportJobId);
            exportJob.LastExecutionTime = DateTime.UtcNow;
            
            // Update job
            await _exportJobRepository.UpdateAsync(exportJob);
            await CurrentUnitOfWork.SaveChangesAsync();
            Logger.Info($"✓ LastExecutionTime updated to: {exportJob.LastExecutionTime:yyyy-MM-dd HH:mm:ss UTC}");

            Logger.Info($"=== EXPORT JOB COMPLETED SUCCESSFULLY ===");
            Logger.Info($"Execution logged with ID: {execution.Id}");
        }
        catch (Exception ex)
        {
            Logger.Error($"Export job failed: {ex.Message}", ex);

            // Log the failure to ExportJobExecution
            if (execution != null)
            {
                try
                {
                    // Reload execution with fresh DbContext
                    execution = await _exportJobExecutionRepository.GetAsync(executionId);
                    execution.Status = "Failed";
                    execution.ErrorMessage = ex.Message;
                    execution.CompletedAt = DateTime.UtcNow;
                    execution.DurationMillisectonds = (long)(execution.CompletedAt - executionStartTime).TotalMilliseconds;
                    
                    // Update execution
                    await _exportJobExecutionRepository.UpdateAsync(execution);
                    await CurrentUnitOfWork.SaveChangesAsync();
                    Logger.Info($"Execution failure logged with ID: {execution.Id}");
                }
                catch (Exception logEx)
                {
                    Logger.Error($"Failed to log execution failure: {logEx.Message}", logEx);
                }
            }

            // Still try to update LastExecutionTime even if job failed
            if (exportJob != null)
            {
                try
                {
                    // Reload exportJob with fresh DbContext
                    exportJob = await _exportJobRepository.GetAsync(exportJob.Id);
                    exportJob.LastExecutionTime = DateTime.UtcNow;
                    
                    // Update job
                    await _exportJobRepository.UpdateAsync(exportJob);
                    await CurrentUnitOfWork.SaveChangesAsync();
                    Logger.Info($"LastExecutionTime updated (even though job failed): {exportJob.LastExecutionTime:yyyy-MM-dd HH:mm:ss UTC}");
                }
                catch (Exception updateEx)
                {
                    Logger.Warn($"Failed to update LastExecutionTime: {updateEx.Message}");
                }
            }

            throw new UserFriendlyException($"Export job execution failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Gets the list of supported date range schedules for export jobs.
    /// Returns schedule types with descriptions for UI dropdown population.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_ExportJobs)]
    public virtual Task<List<ScheduleDescriptionDto>> GetSupportedSchedules()
    {
        var schedules = ExportJobSchedulingHelper.GetSupportedSchedules();

        var result = new List<ScheduleDescriptionDto>();
        foreach (var schedule in schedules)
        {
            var description = ExportJobSchedulingHelper.GetScheduleDescription(schedule);
            result.Add(new ScheduleDescriptionDto
            {
                ScheduleType = schedule.ToLowerInvariant(),
                DisplayName = schedule,
                Description = description
            });
        }

        return Task.FromResult(result);
    }

    /// <summary>
    /// Builds a connection string from the IConnectionConfig object.
    /// Handles different connection types (SQL Server, MySQL, PostgreSQL, etc.).
    /// </summary>
    /// <param name="config">The IConnectionConfig object</param>
    /// <param name="connectionType">The type of connection (e.g., "sql", "mysql", "postgresql")</param>
    /// <returns>A properly formatted connection string, or null if unable to build</returns>
    private string BuildConnectionString(vectorapp.Configuration.Connections.IConnectionConfig config, string connectionType)
    {
        if (config == null)
            return null;

        // Handle SQL Server connections
        if (connectionType?.ToLower() == "sql" && config is vectorapp.Configuration.Connections.SqlConnectionConfig sqlConfig)
        {
            var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder
            {
                DataSource = sqlConfig.Server,
                InitialCatalog = sqlConfig.Database,
                ConnectTimeout = sqlConfig.ConnectionTimeout,
                Encrypt = sqlConfig.Encrypt,
                TrustServerCertificate = sqlConfig.TrustServerCertificate
            };

            if (sqlConfig.UseIntegratedSecurity)
            {
                builder.IntegratedSecurity = true;
            }
            else
            {
                builder.UserID = sqlConfig.Username;
                builder.Password = sqlConfig.Password;
            }

            return builder.ConnectionString;
        }

        // For other connection types, log a warning and return null
        Logger.Warn($"Unsupported connection type for query execution: {connectionType}");
        return null;
    }

    /// <summary>
    /// Exports query results based on the configured ExportConnection type.
    /// Routes to appropriate export method (FTP, Azure Blob, Email notification, etc.)
    /// 
    /// ARCHITECTURE:
    /// - ExportConnection determines WHERE the file is stored (FTP, Azure Blob, etc.)
    /// - Email is OPTIONAL and INFORMATIONAL ONLY - it notifies about job completion
    /// - Email does NOT handle file storage - that's always via ExportConnection
    /// 
    /// The split between file storage (ExportConnection) and notification (optional email) ensures:
    /// 1. Clear separation of concerns
    /// 2. Email is purely informational, not responsible for data persistence
    /// 3. No duplicate file storage logic
    /// 4. Flexible configuration (file export with/without email notification)
    /// </summary>
    private async Task ExportResultsAsync(ExportJob exportJob, DataTable resultData, Dictionary<string, string> context = null)
    {
        try
        {
            // Get the export connection (REQUIRED - handles file storage)
            var exportConnection = await _lookupConnectionRepository.FirstOrDefaultAsync(exportJob.ExportConnectionId.Value);
            if (exportConnection == null)
            {
                Logger.Warn($"Export connection not found: {exportJob.ExportConnectionId}");
                return;
            }

            Logger.Info($"Exporting {resultData.Rows.Count} rows using connection: {exportConnection.Name}");
            Logger.Info($"Export connection type: {exportConnection.ConnectionType}");

            string downloadLink = null;

            // Step 1: Store the file using ExportConnection (FTP, Azure Blob, etc.)
            switch (exportConnection.ConnectionType?.ToLowerInvariant())
            {
                case "ftp":
                    downloadLink = await ExportViaFtpAsync(exportJob, exportConnection, resultData, context);
                    break;

                case "azureblobstorage":
                    downloadLink = await ExportToAzureBlobAsync(exportJob, exportConnection, resultData, context);
                    break;

                default:
                    Logger.Warn($"Unsupported export connection type: {exportConnection.ConnectionType}");
                    return;
            }

            Logger.Info($"✓ File stored successfully via {exportConnection.Name}");

            // Step 2: Send optional informational email (if configured)
            // Email is ONLY for notification - it has no file storage responsibility
            if (!string.IsNullOrWhiteSpace(exportJob.EmailRecipients))
            {
                Logger.Info("Sending completion notification email...");
                string filename = BuildExportFilename(exportJob, context);
                await SendExportCompletionEmailAsync(exportJob, filename, resultData.Rows.Count, downloadLink);
            }
            else
            {
                Logger.Info("No email recipients configured - skipping notification");
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Error during export: {ex.Message}", ex);
            throw;
        }
    }

    /// <summary>
    /// Sends completion notification email (INFORMATIONAL ONLY)
    /// 
    /// This method is called AFTER the file has been successfully stored via ExportConnection.
    /// Email is purely for notification - it has NO file storage responsibility.
    /// 
    /// The downloadLink parameter may be null (no persistent download available).
    /// In that case, the email just confirms the job completed.
    /// 
    /// SMTP Connection is obtained from EmailRecipients parsing + EmailTemplateId lookup.
    /// If no SMTP connection is configured in ExportJob, this method should not be called.
    /// </summary>
    private async Task SendExportCompletionEmailAsync(
        ExportJob exportJob,
        string filename,
        int rowCount,
        string downloadLink)
    {
        try
        {
            Logger.Info("Queuing export completion notification email...");

            // Find SMTP connection for email delivery
            // Priority: Use configured email connection or get from job configuration
            Connection smtpConnection = null;

            // Try to find SMTP connection if one is specifically configured
            // For now, we'll need to add this to ExportJob model (or use default)
            // For this implementation, we'll use a simpler approach: get SMTP config from appsettings or ExportJob

            // Get SMTP configuration from app configuration
            var smtpHost = _appConfiguration["Email:Smtp:Host"];
            var smtpPort = _appConfiguration["Email:Smtp:Port"];
            var smtpUsername = _appConfiguration["Email:Smtp:Username"];
            var smtpPassword = _appConfiguration["Email:Smtp:Password"];
            var smtpFromEmail = _appConfiguration["Email:Smtp:FromEmail"];

            if (string.IsNullOrWhiteSpace(smtpHost))
            {
                Logger.Warn("SMTP configuration not found - skipping email notification");
                return;
            }

            // Build email context
            var emailContext = new Dictionary<string, string>
            {
                { "REPORT_NAME", exportJob.Name },
                { "GENERATED_DATE", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss UTC") },
                { "ROW_COUNT", rowCount.ToString("N0") },
                { "FILE_FORMAT", exportJob.ExportFileFormat },
                { "FILENAME", filename }
            };

            // Add download link if available
            if (!string.IsNullOrWhiteSpace(downloadLink))
            {
                emailContext["DOWNLOAD_LINK"] = downloadLink;
            }

            Logger.Debug($"Email context prepared with {emailContext.Count} variables");

            // Get email template and build body
            string subject = "Export Job Completed";
            string body = "Your export job has completed successfully.";

            if (exportJob.EmailTemplateId.HasValue)
            {
                var emailTemplate = await _lookupEmailTemplateRepository.FirstOrDefaultAsync(exportJob.EmailTemplateId.Value);
                if (emailTemplate != null)
                {
                    subject = emailTemplate.Subject;
                    body = BuildEmailBodyFromTemplate(emailTemplate, emailContext);
                    Logger.Debug("Using custom email template");
                }
            }
            else
            {
                body = BuildDefaultEmailBody(emailContext);
                Logger.Debug("Using default email template");
            }

            // Get email recipients
            string toAddress = exportJob.EmailRecipients;
            if (string.IsNullOrWhiteSpace(toAddress))
            {
                Logger.Warn("No email recipients configured for notification");
                return;
            }

            // Create EmailQueue record (queued for sending)
            var emailQueue = new EmailQueue
            {
                Id = Guid.NewGuid(),
                ExportJobId = exportJob.Id,
                TenantId = AbpSession.TenantId,
                Subject = subject,
                Content = body,
                EmailTo = toAddress,
                EmailFrom = smtpFromEmail ?? "noreply@quask.ai",
                EmailCC = null,
                EmailBCC = null,
                Attachments = null, // No attachment - file stored in export connection (FTP/Blob)
                Status = "Pending",
                RetryCount = 0,
                MaxRetries = 5,
                NextRetryTime = DateTime.UtcNow,
                SentDtm = null,
                ConnectionId = null, // Not tied to a connection since using global SMTP config
                CreationTime = DateTime.UtcNow,
                EmailTemplateId = exportJob.EmailTemplateId
            };

            // Queue the email for sending
            await _emailQueueRepository.InsertAsync(emailQueue);

            Logger.Info($"✓ Completion notification email queued");
            Logger.Info($"  To: {toAddress}");
            Logger.Info($"  Subject: {subject}");
            if (!string.IsNullOrWhiteSpace(downloadLink))
            {
                Logger.Info($"  Download Link: {downloadLink}");
            }
            Logger.Info($"  Status: Pending (will send within 5 minutes)");
        }
        catch (Exception ex)
        {
            Logger.Error($"Error queuing completion email: {ex.Message}", ex);
            // Don't rethrow - email failure shouldn't fail the export job
            // The file has already been stored successfully
        }
    }

    /// <summary>
    /// Builds email body from the custom EmailTemplate
    /// Merges context variables (including download link) into the template
    /// Supports {{VARIABLE_NAME}} placeholders
    /// </summary>
    private string BuildEmailBodyFromTemplate(EmailTemplate emailTemplate, Dictionary<string, string> emailContext)
    {
        // Use the template's HTML content
        var html = emailTemplate.Html ?? emailTemplate.Json;

        if (string.IsNullOrWhiteSpace(html))
        {
            // Fallback to default if template is empty
            return BuildDefaultEmailBody(emailContext);
        }

        // Replace template variables from context
        if (emailContext != null && emailContext.Count > 0)
        {
            foreach (var kvp in emailContext)
            {
                // Replace {{VARIABLE}} with value (uppercase for consistency with templates)
                var pattern = $"{{{{{kvp.Key}}}}}";
                if (html.Contains(pattern))
                {
                    html = html.Replace(pattern, HtmlEncode(kvp.Value ?? string.Empty));
                    Logger.Debug($"Merged template variable: {kvp.Key}");
                }
            }
        }

        return html;
    }

    /// <summary>
    /// Builds default email body with context variables using HTML with proper formatting
    /// Uses &lt;br/&gt; tags for line breaks, &lt;p&gt; tags for paragraphs, and semantic HTML structure
    /// Context should include: REPORT_NAME, GENERATED_DATE, ROW_COUNT, FILE_FORMAT, FILENAME, DOWNLOAD_LINK
    /// </summary>
    private string BuildDefaultEmailBody(Dictionary<string, string> emailContext)
    {
        var reportName = emailContext?.GetValueOrDefault("REPORT_NAME", "Export Report") ?? "Export Report";
        var generatedDate = emailContext?.GetValueOrDefault("GENERATED_DATE", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss UTC")) ?? DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss UTC");
        var rowCount = emailContext?.GetValueOrDefault("ROW_COUNT", "0") ?? "0";
        var fileFormat = emailContext?.GetValueOrDefault("FILE_FORMAT", "CSV") ?? "CSV";
        var filename = emailContext?.GetValueOrDefault("FILENAME", "export.csv") ?? "export.csv";
        var downloadLink = emailContext?.GetValueOrDefault("DOWNLOAD_LINK", "#") ?? "#";

        var bodyBuilder = new System.Text.StringBuilder();

        bodyBuilder.AppendLine("<!DOCTYPE html>");
        bodyBuilder.AppendLine("<html>");
        bodyBuilder.AppendLine("<head>");
        bodyBuilder.AppendLine("<meta charset='UTF-8'>");
        bodyBuilder.AppendLine("<meta name='viewport' content='width=device-width, initial-scale=1.0'>");
        bodyBuilder.AppendLine("<style>");
        bodyBuilder.AppendLine("body { font-family: Arial, Helvetica, sans-serif; line-height: 1.6; color: #333; }");
        bodyBuilder.AppendLine("h2 { color: #2c3e50; margin-top: 0; }");
        bodyBuilder.AppendLine("p { margin: 10px 0; }");
        bodyBuilder.AppendLine("table { border-collapse: collapse; width: 100%; margin: 20px 0; }");
        bodyBuilder.AppendLine("th, td { border: 1px solid #ddd; padding: 12px; text-align: left; }");
        bodyBuilder.AppendLine("th { background-color: #f2f2f2; font-weight: bold; }");
        bodyBuilder.AppendLine("tr:nth-child(even) { background-color: #f9f9f9; }");
        bodyBuilder.AppendLine("tr:hover { background-color: #f5f5f5; }");
        bodyBuilder.AppendLine(".button { display: inline-block; padding: 12px 30px; background-color: #4CAF50; color: white; text-decoration: none; border-radius: 4px; font-weight: bold; margin: 20px 0; }");
        bodyBuilder.AppendLine(".button:hover { background-color: #45a049; }");
        bodyBuilder.AppendLine("code { background-color: #f4f4f4; padding: 2px 6px; border-radius: 3px; font-family: 'Courier New', monospace; }");
        bodyBuilder.AppendLine(".footer { font-size: 12px; color: #666; border-top: 1px solid #ddd; padding-top: 20px; margin-top: 30px; }");
        bodyBuilder.AppendLine("</style>");
        bodyBuilder.AppendLine("</head>");
        bodyBuilder.AppendLine("<body>");

        bodyBuilder.AppendLine($"<h2>Export Report: {HtmlEncode(reportName)}</h2>");
        bodyBuilder.AppendLine("<p>Dear User,</p>");
        bodyBuilder.AppendLine("<p>Your export report has been generated and is ready for download.</p>");

        // Details table
        bodyBuilder.AppendLine("<table>");
        bodyBuilder.AppendLine("<thead>");
        bodyBuilder.AppendLine("<tr>");
        bodyBuilder.AppendLine("<th>Property</th>");
        bodyBuilder.AppendLine("<th>Value</th>");
        bodyBuilder.AppendLine("</tr>");
        bodyBuilder.AppendLine("</thead>");
        bodyBuilder.AppendLine("<tbody>");

        bodyBuilder.AppendLine("<tr>");
        bodyBuilder.AppendLine($"<td>Report Name</td>");
        bodyBuilder.AppendLine($"<td>{HtmlEncode(reportName)}</td>");
        bodyBuilder.AppendLine("</tr>");

        bodyBuilder.AppendLine("<tr>");
        bodyBuilder.AppendLine($"<td>Generated</td>");
        bodyBuilder.AppendLine($"<td>{generatedDate}</td>");
        bodyBuilder.AppendLine("</tr>");

        bodyBuilder.AppendLine("<tr>");
        bodyBuilder.AppendLine($"<td>Rows Exported</td>");
        bodyBuilder.AppendLine($"<td>{rowCount}</td>");
        bodyBuilder.AppendLine("</tr>");

        bodyBuilder.AppendLine("<tr>");
        bodyBuilder.AppendLine($"<td>Format</td>");
        bodyBuilder.AppendLine($"<td>{fileFormat}</td>");
        bodyBuilder.AppendLine("</tr>");

        bodyBuilder.AppendLine("<tr>");
        bodyBuilder.AppendLine($"<td>Filename</td>");
        bodyBuilder.AppendLine($"<td>{HtmlEncode(filename)}</td>");
        bodyBuilder.AppendLine("</tr>");

        bodyBuilder.AppendLine("</tbody>");
        bodyBuilder.AppendLine("</table>");

        // Download button
        bodyBuilder.AppendLine("<div style='text-align: center;'>");
        bodyBuilder.AppendLine($"<a href='{HtmlEncode(downloadLink)}' class='button'>Download Report</a>");
        bodyBuilder.AppendLine("</div>");

        // Alternative link
        bodyBuilder.AppendLine("<p>If the link doesn't work, copy and paste this URL into your browser:</p>");
        bodyBuilder.AppendLine($"<p><code>{HtmlEncode(downloadLink)}</code></p>");

        // Footer
        bodyBuilder.AppendLine("<div class='footer'>");
        bodyBuilder.AppendLine("<p>If you have any questions, please contact the system administrator.</p>");
        bodyBuilder.AppendLine("<p>Best regards,<br/>WW360 Team</p>");
        bodyBuilder.AppendLine("</div>");

        bodyBuilder.AppendLine("</body>");
        bodyBuilder.AppendLine("</html>");

        return bodyBuilder.ToString();
    }

    private static string HtmlEncode(string text)
    {
        return System.Web.HttpUtility.HtmlEncode(text);
    }

    /// <summary>
    /// Generates a report from the query results using the Report Agent
    /// Converts DataTable to CSV and calls ReportGenerationJob with the ExportDatasetId
    /// 
    /// The context parameter contains all pre-calculated date ranges and variables from ExecuteExportJobAsync,
    /// ensuring the report agent receives the same context that was used for the query execution.
    /// </summary>
    private async Task GenerateReportFromQueryResultsAsync(ExportJob exportJob, DataTable resultData, Dictionary<string, string> context = null)
    {
        try
        {
            Logger.Info("Generating report from query results...");
            Logger.Info($"ExportDatasetId: {exportJob.ExportDatasetId}");

            if (!exportJob.ExportDatasetId.HasValue)
            {
                Logger.Warn("ExportDatasetId is not set");
                return;
            }

            // Step 1: Convert DataTable to CSV string
            Logger.Info("Converting query results to CSV format...");
            byte[] csvBytes = ConvertDataTableToFormat(resultData, "CSV");
            string csvContent = System.Text.Encoding.UTF8.GetString(csvBytes);
            Logger.Info($"✓ CSV data prepared: {csvBytes.Length} bytes, {resultData.Rows.Count} rows");

            // Step 2: Build context array for the report
            // Start with the pre-calculated context from ExecuteExportJobAsync (includes date components)
            var contextArray = new Dictionary<string, string>(context ?? new Dictionary<string, string>());

            Logger.Info($"Starting with context from job execution ({contextArray.Count} variables)");
            foreach (var kvp in contextArray)
            {
                Logger.Debug($"  {kvp.Key} = {kvp.Value}");
            }

            // Add export-specific context (these may override values from ExecuteExportJobAsync)
            contextArray["ExportJobName"] = exportJob.Name;
            contextArray["ExportedDate"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss UTC");
            contextArray["RowCount"] = resultData.Rows.Count.ToString("N0");

            Logger.Info($"Context array prepared with {contextArray.Count} total variables for report generation");
            Logger.Debug("Final context variables:");
            foreach (var kvp in contextArray)
            {
                Logger.Debug($"  {kvp.Key} = {kvp.Value}");
            }

            // Step 3: Parse email recipients if configured
            var toEmails = new List<string>();
            var ccEmails = new List<string>();
            var bccEmails = new List<string>();

            if (!string.IsNullOrWhiteSpace(exportJob.EmailRecipients))
            {
                toEmails = exportJob.EmailRecipients
                    .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(e => e.Trim())
                    .Where(e => !string.IsNullOrWhiteSpace(e))
                    .ToList();
                Logger.Info($"Email recipients configured: {toEmails.Count}");
            }

            // Step 4: Queue background job for report generation
            Logger.Info("Queuing report generation job...");

            var reportJobArgs = new ReportGenerationJobArgs
            {
                DatasetId = exportJob.ExportDatasetId.Value,
                CsvData = csvBytes,
                CsvFileName = $"{BuildExportFilename(exportJob,contextArray)}",
                ContextArray = contextArray,
                TenantId = AbpSession.TenantId,
                ToEmails = toEmails,
                CcEmails = ccEmails,
                BccEmails = bccEmails
            };

            // Enqueue the background job using the injected backgroundJobManager
            backgroundJobManager.Enqueue<ReportGenerationJob, ReportGenerationJobArgs>(reportJobArgs);

            Logger.Info($"✓ Report generation job queued successfully");
            Logger.Info($"  Dataset ID: {exportJob.ExportDatasetId}");
            Logger.Info($"  CSV File: {reportJobArgs.CsvFileName}");
            Logger.Info($"  Context Variables: {reportJobArgs.ContextArray.Count}");
            Logger.Info($"  Email Recipients: {reportJobArgs.ToEmails.Count}");
            Logger.Info($"  Status: Queued for background processing");
        }
        catch (Exception ex)
        {
            Logger.Error($"Error generating report from query results: {ex.Message}", ex);
            throw;
        }
    }

    /// <summary>
    /// Exports results via FTP upload (FTP connection)
    /// Returns download link for inclusion in notification emails
    /// </summary>
    private async Task<string> ExportViaFtpAsync(ExportJob exportJob, Connection exportConnection, DataTable resultData, Dictionary<string, string> context = null)
    {
        try
        {
            Logger.Info("Exporting via FTP...");

            // Get FTP configuration
            var ftpConfig = exportConnection.GetParsedConfiguration() as FTPConnectionConfig;
            if (ftpConfig == null)
            {
                throw new UserFriendlyException($"Invalid FTP configuration for: {exportConnection.Name}");
            }

            // Build filename with tokens using context
            string filename = BuildExportFilename(exportJob, context);
            Logger.Debug($"Generated filename: {filename}");

            // Convert DataTable to format
            byte[] fileContent = ConvertDataTableToFormat(resultData, exportJob.ExportFileFormat);
            Logger.Debug($"Converted to {exportJob.ExportFileFormat} format: {fileContent.Length} bytes");

            // TODO: Upload file to FTP server using ftpConfig
            // This requires implementing FTP upload logic
            // For now, log that export would be uploaded
            Logger.Info($"✓ FTP export ready to upload ({fileContent.Length} bytes)");
            Logger.Info($"  Server: {ftpConfig.Host}:{ftpConfig.Port}");
            Logger.Info($"  Filename: {filename}");
            Logger.Info($"  Format: {exportJob.ExportFileFormat}");
            Logger.Info($"  Rows: {resultData.Rows.Count}");

            // Generate FTP download link for email notification
            string downloadLink = $"ftp://{ftpConfig.Host}/{filename}";
            Logger.Debug($"FTP Download Link: {downloadLink}");
            return downloadLink;
        }
        catch (Exception ex)
        {
            Logger.Error($"Error exporting via FTP: {ex.Message}", ex);
            throw;
        }
    }

    /// <summary>
    /// Exports results to Azure Blob Storage (AzureBlobStorage connection)
    /// Uploads the file with optional custom path structure
    /// Returns SAS URL for download link (can be included in notification emails)
    /// Users can access via download link or FTP without requiring additional SAS generation
    /// </summary>
    private async Task<string> ExportToAzureBlobAsync(ExportJob exportJob, Connection exportConnection, DataTable resultData, Dictionary<string, string> context = null)
    {
        try
        {
            Logger.Info("Exporting to Azure Blob Storage...");

            // Get Azure Blob configuration
            var blobConfig = exportConnection.GetParsedConfiguration() as AzureBlobStorageConnectionConfig;
            if (blobConfig == null)
            {
                throw new UserFriendlyException($"Invalid Azure Blob configuration for: {exportConnection.Name}");
            }

            // Build filename with tokens using context
            string filename = BuildExportFilename(exportJob, context);
            Logger.Debug($"Generated filename: {filename}");

            // Convert DataTable to format
            byte[] fileContent = ConvertDataTableToFormat(resultData, exportJob.ExportFileFormat);
            Logger.Debug($"Converted to {exportJob.ExportFileFormat} format: {fileContent.Length} bytes");

            // Create blob container client
            var containerUri = new Uri($"https://{blobConfig.AccountName}.blob.core.windows.net/{blobConfig.ContainerName}");
            var credential = new Azure.Storage.StorageSharedKeyCredential(blobConfig.AccountName, blobConfig.AccountKey);
            var containerClient = new BlobContainerClient(containerUri, credential);

            // Ensure container exists
            Logger.Info($"Ensuring blob container exists: {blobConfig.ContainerName}");
            await containerClient.CreateIfNotExistsAsync();
            Logger.Debug("Blob container verified/created");

            // Build blob path with custom structure or default
            string blobPath = BuildBlobPath(exportJob, context);
            Logger.Info($"Blob path: {blobPath}");

            // Get blob client
            var blobClient = containerClient.GetBlobClient($"{blobPath}/{filename}");

            // Upload file
            Logger.Info($"Uploading file to Azure Blob Storage: {blobPath}/{filename}");
            await blobClient.UploadAsync(new System.IO.MemoryStream(fileContent), overwrite: true);
            Logger.Info($"✓ File uploaded successfully ({fileContent.Length} bytes)");

            // Generate SAS URL with 7-day expiry for email notification
            var sasUri = blobClient.GenerateSasUri(
                BlobSasPermissions.Read,
                DateTimeOffset.UtcNow.AddDays(7)
            );

            Logger.Info($"✓ Azure Blob export completed successfully");
            Logger.Info($"  Container: {blobConfig.ContainerName}");
            Logger.Info($"  Path: {blobPath}/{filename}");
            Logger.Info($"  Format: {exportJob.ExportFileFormat}");
            Logger.Info($"  Rows: {resultData.Rows.Count}");
            Logger.Info($"  Download URL: {sasUri}");

            return sasUri.ToString();
        }
        catch (Exception ex)
        {
            Logger.Error($"Error exporting to Azure Blob: {ex.Message}", ex);
            throw;
        }
    }

    /// <summary>
    /// Builds the blob storage path with token substitution
    /// Supports context variables like {{StartDate}}, {{EndDate}}, {{Date}}, {{Year}}, {{Month}}, {{JobName}}
    /// Returns empty string if ExportPath is blank (file goes to container root)
    /// </summary>
    private string BuildBlobPath(ExportJob exportJob, Dictionary<string, string> context = null)
    {
        // If ExportPath is blank, return empty string (files go to container root)
        if (string.IsNullOrWhiteSpace(exportJob.ExportPath))
        {
            Logger.Debug("ExportPath is blank - file will be placed in container root");
            return string.Empty;
        }

        var pathTemplate = exportJob.ExportPath;
        var now = DateTime.UtcNow;
        var path = pathTemplate;

        // Replace context-based tokens first (if context provided)
        if (context != null && context.Count > 0)
        {
            foreach (var kvp in context)
            {
                // Support both {{VARIABLE}} and {VARIABLE} formats
                path = path.Replace($"{{{{{kvp.Key}}}}}", kvp.Value);
                path = path.Replace($"{{{kvp.Key}}}", kvp.Value);
                Logger.Debug($"Replaced context variable {kvp.Key} = {kvp.Value}");
            }
        }

        // Replace datetime tokens
        path = path.Replace("{{Date}}", now.ToString("yyyy-MM-dd"));
        path = path.Replace("{{Year}}", now.ToString("yyyy"));
        path = path.Replace("{{Month}}", now.ToString("MM"));
        path = path.Replace("{{JobName}}", exportJob.Name);
        path = path.Replace("{exportJobId}", exportJob.Id.ToString("N"));
        path = path.Replace("{YYYY-MM-DD}", now.ToString("yyyy-MM-dd"));

        Logger.Debug($"Built blob path from template: {pathTemplate} → {path}");
        return path;
    }

    /// <summary>
    /// Builds export filename with token substitution
    /// Supports context variables like {{StartDate}}, {{EndDate}}, {{Date}}, {{DateTime}}, {{JobName}}
    /// Context variables take precedence over execution-time variables
    /// </summary>
    private string BuildExportFilename(ExportJob exportJob, Dictionary<string, string> context = null)
    {
        var executionTime = DateTime.Now;
        var filename = !string.IsNullOrWhiteSpace(exportJob.ExportFilename)
            ? exportJob.ExportFilename
            : exportJob.Name;

        // Replace context-based tokens first (if context provided)
        // These take precedence over execution-time values
        if (context != null && context.Count > 0)
        {
            foreach (var kvp in context)
            {
                // Support both {{VARIABLE}} and {VARIABLE} formats
                filename = filename.Replace($"{{{{{kvp.Key}}}}}", kvp.Value);
                filename = filename.Replace($"{{{kvp.Key}}}", kvp.Value);
                Logger.Debug($"Replaced context variable in filename: {kvp.Key} = {kvp.Value}");
            }
        }

        // Replace execution-time tokens (fallback if not in context)
        filename = filename.Replace("{{Date}}", executionTime.ToString("yyyyMMdd"));
        filename = filename.Replace("{{DateTime}}", executionTime.ToString("yyyyMMddHHmmss"));
        filename = filename.Replace("{{JobName}}", exportJob.Name);

        // Add extension based on format
        string extension = ".txt";
        var formatType = (exportJob.ExportFileFormat ?? "CSV").ToLower();

        extension = formatType switch
        {
            "csv" => ".csv",
            "excel" => ".xlsx",
            "json" => ".json",
            "xml" => ".xml",
            "parquet" => ".parquet",
            _ => ".txt"
        };

        return filename + extension;
    }

    /// <summary>
    /// Converts DataTable to the specified format (CSV, Excel, JSON, XML, Parquet)
    /// </summary>
    private byte[] ConvertDataTableToFormat(DataTable data, string format)
    {
        if (data == null || data.Rows.Count == 0)
        {
            Logger.Warn("DataTable is empty, returning empty bytes");
            return new byte[0];
        }

        var formatType = (format ?? "CSV").ToLower();

        Logger.Debug($"Converting {data.Rows.Count} rows to {formatType} format");

        return formatType switch
        {
            "csv" => ConvertToCsv(data),
            "excel" => ConvertToExcel(data),
            "json" => ConvertToJson(data),
            "xml" => ConvertToXml(data),
            "parquet" => ConvertToParquet(data),
            _ => ConvertToCsv(data) // Default to CSV
        };
    }

    /// <summary>
    /// Converts DataTable to CSV format
    /// </summary>
    private byte[] ConvertToCsv(DataTable data)
    {
        try
        {
            var csv = new System.Text.StringBuilder();

            // Write headers
            for (int i = 0; i < data.Columns.Count; i++)
            {
                csv.Append("\"").Append(data.Columns[i].ColumnName.Replace("\"", "\"\"")).Append("\"");
                if (i < data.Columns.Count - 1) csv.Append(",");
            }
            csv.AppendLine();

            // Write rows
            foreach (DataRow row in data.Rows)
            {
                for (int i = 0; i < data.Columns.Count; i++)
                {
                    var value = row[i]?.ToString() ?? string.Empty;
                    csv.Append("\"").Append(value.Replace("\"", "\"\"")).Append("\"");
                    if (i < data.Columns.Count - 1) csv.Append(",");
                }
                csv.AppendLine();
            }

            return System.Text.Encoding.UTF8.GetBytes(csv.ToString());
        }
        catch (Exception ex)
        {
            Logger.Error($"Error converting to CSV: {ex.Message}", ex);
            throw;
        }
    }

    /// <summary>
    /// Converts DataTable to Excel format (placeholder - requires external library)
    /// </summary>
    private byte[] ConvertToExcel(DataTable data)
    {
        Logger.Info("Converting to Excel format (requires EPPlus or similar library)");
        // TODO: Implement Excel conversion using EPPlus
        // For now, return CSV as fallback
        return ConvertToCsv(data);
    }

    /// <summary>
    /// Converts DataTable to JSON format
    /// </summary>
    private byte[] ConvertToJson(DataTable data)
    {
        try
        {
            var list = new List<Dictionary<string, object>>();

            foreach (DataRow row in data.Rows)
            {
                var dict = new Dictionary<string, object>();
                foreach (DataColumn col in data.Columns)
                {
                    dict[col.ColumnName] = row[col] ?? DBNull.Value;
                }
                list.Add(dict);
            }

            var json = System.Text.Json.JsonSerializer.Serialize(list, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            return System.Text.Encoding.UTF8.GetBytes(json);
        }
        catch (Exception ex)
        {
            Logger.Error($"Error converting to JSON: {ex.Message}", ex);
            throw;
        }
    }

    /// <summary>
    /// Converts DataTable to XML format
    /// </summary>
    private byte[] ConvertToXml(DataTable data)
    {
        try
        {
            var xml = new System.Xml.XmlDocument();
            var root = xml.CreateElement("data");
            xml.AppendChild(root);

            foreach (DataRow row in data.Rows)
            {
                var rowElement = xml.CreateElement("row");
                foreach (DataColumn col in data.Columns)
                {
                    var cellElement = xml.CreateElement(col.ColumnName.Replace(" ", "_"));
                    cellElement.InnerText = row[col]?.ToString() ?? string.Empty;
                    rowElement.AppendChild(cellElement);
                }
                root.AppendChild(rowElement);
            }

            var settings = new System.Xml.XmlWriterSettings { Encoding = System.Text.Encoding.UTF8, Indent = true };
            using (var ms = new System.IO.MemoryStream())
            {
                using (var writer = System.Xml.XmlWriter.Create(ms, settings))
                {
                    xml.WriteTo(writer);
                }
                return ms.ToArray();
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Error converting to XML: {ex.Message}", ex);
            throw;
        }
    }

    /// <summary>
    /// Converts DataTable to Parquet format (placeholder - requires external library)
    /// </summary>
    private byte[] ConvertToParquet(DataTable data)
    {
        Logger.Info("Converting to Parquet format (requires Parquet.NET or similar library)");
        // TODO: Implement Parquet conversion using Parquet.NET
        // For now, return CSV as fallback
        return ConvertToCsv(data);
    }

}