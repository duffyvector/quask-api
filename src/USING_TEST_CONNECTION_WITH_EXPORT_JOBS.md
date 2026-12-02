# Using TestConnectionAsync with Export Jobs

## Integration Pattern

Since you have `ExecuteExportJobAsync`, you can now validate the connection before executing:

---

## 1. Enhance ExecuteExportJobAsync

**File:** `src/vectorapp.Application/Configuration/ExportJobsAppService.cs`

### Current Implementation
```csharp
public virtual async Task ExecuteExportJobAsync(Guid exportJobId)
{
    // ... existing code ...
    
    var importConnection = await _lookupConnectionRepository.FirstOrDefaultAsync(exportJobId.ImportConnectionId.Value);
    if (importConnection == null)
        throw new UserFriendlyException("Import connection not found.");
    
    // Execute query...
}
```

### Enhanced with Connection Testing
```csharp
public virtual async Task ExecuteExportJobAsync(Guid exportJobId)
{
    try
    {
        Logger.Info($"=== EXPORT JOB STARTING ===");
        Logger.Info($"Job ID: {exportJobId}");

        // Step 1: Get the export job
        var exportJob = await _exportJobRepository.GetAsync(exportJobId);
        if (exportJob == null)
            throw new UserFriendlyException("Export job not found.");

        // Step 2: Validate import connection
        if (exportJob.ImportConnectionId == null)
            throw new UserFriendlyException("Import connection not configured for this export job.");

        var importConnection = await _lookupConnectionRepository.FirstOrDefaultAsync(exportJob.ImportConnectionId.Value);
        if (importConnection == null)
            throw new UserFriendlyException("Import connection not found.");

        Logger.Info($"Import Connection: {importConnection.Name}");

        // ? NEW: Test the connection before proceeding
        Logger.Info("Testing import connection...");
        var connectionTest = await _connectionsAppService.TestConnectionAsync(
            new EntityDto<Guid> { Id = importConnection.Id });

        if (!connectionTest.IsConnected)
        {
            Logger.Error($"Connection test failed: {connectionTest.ErrorMessage}");
            throw new UserFriendlyException(
                $"Cannot execute export job: Import connection '{importConnection.Name}' is not accessible. " +
                $"Details: {connectionTest.ErrorMessage}");
        }

        Logger.Info($"? Connection test successful");

        // Continue with existing implementation...
        var (startDate, endDate) = ExportJobSchedulingHelper.CalculateDateRange(exportJob);
        var context = ExportJobContextHelper.BuildCombinedContext(startDate, endDate, exportJob.ContextArray);
        var mergedQuery = ExportJobContextHelper.MergeContextIntoQuery(exportJob.Query, context);

        // Get connection string and execute
        var connectionConfig = importConnection.GetParsedConfiguration();
        var connectionString = connectionConfig.ToString();

        Logger.Info("Executing query against import connection...");
        var dynamicExecutor = new DynamicConnectionExecutor();
        var resultData = await dynamicExecutor.ExecuteQueryAsync(connectionString, mergedQuery, CommandType.Text);

        Logger.Info($"? Query executed successfully. Rows returned: {resultData.Rows.Count}");
        Logger.Info($"=== EXPORT JOB COMPLETED SUCCESSFULLY ===");
    }
    catch (Exception ex)
    {
        Logger.Error($"Export job failed: {ex.Message}", ex);
        throw new UserFriendlyException($"Export job execution failed: {ex.Message}");
    }
}
```

---

## 2. Add Dependency

You'll need to inject `IConnectionsAppService` into `ExportJobsAppService`:

**File:** `src/vectorapp.Application/Configuration/ExportJobsAppService.cs`

### Current Constructor
```csharp
public class ExportJobsAppService(
    IRepository<ExportJob, Guid> exportJobRepository,
    IRepository<Connection, Guid> lookupConnectionRepository
) : vectorappAppServiceBase, IExportJobsAppService
{
    private readonly IRepository<ExportJob, Guid> _exportJobRepository = exportJobRepository;
    private readonly IRepository<Connection, Guid> _lookupConnectionRepository = lookupConnectionRepository;
}
```

### Enhanced Constructor
```csharp
public class ExportJobsAppService(
    IRepository<ExportJob, Guid> exportJobRepository,
    IRepository<Connection, Guid> lookupConnectionRepository,
    IConnectionsAppService connectionsAppService  // ? NEW
) : vectorappAppServiceBase, IExportJobsAppService
{
    private readonly IRepository<ExportJob, Guid> _exportJobRepository = exportJobRepository;
    private readonly IRepository<Connection, Guid> _lookupConnectionRepository = lookupConnectionRepository;
    private readonly IConnectionsAppService _connectionsAppService = connectionsAppService;  // ? NEW
}
```

---

## 3. Create a Connection Validation Helper

**File:** `src/vectorapp.Application/Configuration/Helpers/ExportJobConnectionValidator.cs` (New)

```csharp
using System;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Domain.Repositories;
using Abp.Logging;
using Abp.UI;
using vectorapp.Configuration;

namespace vectorapp.Configuration.Helpers;

/// <summary>
/// Helper class for validating connections used in export jobs.
/// Centralizes connection validation logic for reuse across the application.
/// </summary>
public class ExportJobConnectionValidator
{
    private readonly IConnectionsAppService _connectionsAppService;
    private readonly IRepository<Connection, Guid> _connectionRepository;
    private readonly ILogger _logger;

    public ExportJobConnectionValidator(
        IConnectionsAppService connectionsAppService,
        IRepository<Connection, Guid> connectionRepository,
        ILogger logger)
    {
        _connectionsAppService = connectionsAppService;
        _connectionRepository = connectionRepository;
        _logger = logger;
    }

    /// <summary>
    /// Validates that an import connection is accessible before execution.
    /// </summary>
    /// <returns>True if valid, throws exception if invalid</returns>
    public async Task<bool> ValidateImportConnectionAsync(Guid? connectionId, string connectionName = "Import Connection")
    {
        if (connectionId == null)
            throw new UserFriendlyException($"{connectionName} not configured.");

        var connection = await _connectionRepository.FirstOrDefaultAsync(connectionId.Value);
        if (connection == null)
            throw new UserFriendlyException($"{connectionName} not found.");

        _logger.Info($"Testing {connectionName}: {connection.Name}");

        var testResult = await _connectionsAppService.TestConnectionAsync(
            new EntityDto<Guid> { Id = connection.Id });

        if (!testResult.IsConnected)
        {
            _logger.Warn($"{connectionName} test failed: {testResult.ErrorMessage}");
            throw new UserFriendlyException(
                $"Cannot execute: {connectionName} '{connection.Name}' is not accessible. " +
                $"Error: {testResult.ErrorMessage}");
        }

        _logger.Info($"? {connectionName} test successful");
        return true;
    }

    /// <summary>
    /// Validates both import and export connections for an export job.
    /// </summary>
    public async Task<bool> ValidateExportJobConnectionsAsync(
        Guid? importConnectionId,
        Guid? exportConnectionId = null,
        Guid? exportDatasetId = null)
    {
        // Validate import connection (required)
        await ValidateImportConnectionAsync(importConnectionId, "Import Connection");

        // Validate export connection (optional, only if specified)
        if (exportConnectionId.HasValue)
        {
            await ValidateImportConnectionAsync(exportConnectionId.Value, "Export Connection");
        }

        if (exportDatasetId == null && !exportConnectionId.HasValue)
        {
            throw new UserFriendlyException(
                "Export destination not configured. Please specify either an export connection or export dataset.");
        }

        return true;
    }
}
```

---

## 4. Use the Validator in ExportJobsAppService

```csharp
public class ExportJobsAppService(
    IRepository<ExportJob, Guid> exportJobRepository,
    IRepository<Connection, Guid> lookupConnectionRepository,
    IConnectionsAppService connectionsAppService,
    ILogger logger  // ? Already available in vectorappAppServiceBase
) : vectorappAppServiceBase, IExportJobsAppService
{
    private readonly IRepository<ExportJob, Guid> _exportJobRepository = exportJobRepository;
    private readonly IRepository<Connection, Guid> _lookupConnectionRepository = lookupConnectionRepository;
    private readonly IConnectionsAppService _connectionsAppService = connectionsAppService;

    public virtual async Task ExecuteExportJobAsync(Guid exportJobId)
    {
        try
        {
            Logger.Info($"=== EXPORT JOB STARTING ===");
            Logger.Info($"Job ID: {exportJobId}");

            // Get the export job
            var exportJob = await _exportJobRepository.GetAsync(exportJobId);
            if (exportJob == null)
                throw new UserFriendlyException("Export job not found.");

            Logger.Info($"Job Name: {exportJob.Name}");

            // ? NEW: Validate connections using helper
            var validator = new ExportJobConnectionValidator(
                _connectionsAppService,
                _lookupConnectionRepository,
                Logger);

            await validator.ValidateExportJobConnectionsAsync(
                exportJob.ImportConnectionId,
                exportJob.ExportConnectionId,
                exportJob.ExportDatasetId);

            // Calculate date range
            var (startDate, endDate) = ExportJobSchedulingHelper.CalculateDateRange(exportJob);
            Logger.Info($"Date Range: {startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}");

            // Build context
            var context = ExportJobContextHelper.BuildCombinedContext(startDate, endDate, exportJob.ContextArray);
            
            // Merge context into query
            var mergedQuery = ExportJobContextHelper.MergeContextIntoQuery(exportJob.Query, context);
            Logger.Info($"Query prepared successfully");

            // Execute query
            var importConnection = await _lookupConnectionRepository.GetAsync(exportJob.ImportConnectionId.Value);
            var connectionConfig = importConnection.GetParsedConfiguration();
            var connectionString = connectionConfig.ToString();

            var executor = new DynamicConnectionExecutor();
            var resultData = await executor.ExecuteQueryAsync(connectionString, mergedQuery, CommandType.Text);

            Logger.Info($"? Export job completed successfully. Rows: {resultData.Rows.Count}");
        }
        catch (Exception ex)
        {
            Logger.Error($"Export job failed: {ex.Message}", ex);
            throw;
        }
    }
}
```

---

## 5. Benefits of This Integration

? **Connection Validation**
- Fails fast before attempting expensive query execution
- Provides clear error messages to users

? **Better Error Messages**
- Users know exactly which connection failed
- Can see the specific error (credentials, network, etc.)

? **Improved Reliability**
- Prevents "connection lost mid-job" scenarios
- Validates both import and export connections

? **Logging**
- Clear logs of connection tests
- Easier troubleshooting in production

? **Reusability**
- Connection validation can be used in other services
- DRY principle (Don't Repeat Yourself)

---

## 6. Example Usage Flow

```
User requests export job execution
    ?
ExecuteExportJobAsync called
    ?
Load export job from database
    ?
Get import connection
    ?
? TEST CONNECTION (NEW)
    ? (if test fails)
Throw UserFriendlyException with detailed error
    ? (if test succeeds)
Calculate date range
    ?
Build context variables
    ?
Merge context into query
    ?
Get export connection (if specified)
    ?
? TEST EXPORT CONNECTION (NEW, OPTIONAL)
    ? (if test fails)
Throw UserFriendlyException with detailed error
    ? (if test succeeds)
Execute query
    ?
Return results
```

---

## 7. Swagger Testing

After implementing this integration, you can test the flow:

```
1. Swagger: POST /api/services/app/connections/testConnection
   - Test a specific connection
   - Verify it returns isConnected: true

2. Swagger: POST /api/services/app/exportJobs/executeExportJob
   - If connection is invalid, will now fail with clear error
   - If connection is valid, will execute successfully
```

---

## Summary

By integrating `TestConnectionAsync`:

| Before | After |
|--------|-------|
| Job fails mid-execution | Job fails immediately with clear error |
| Hard to debug connection issues | Easy to diagnose connection problems |
| No connection validation | Connections tested before use |
| Users confused by timeouts | Users see specific error messages |

This pattern makes your export jobs more robust and user-friendly!

---

**Status:** Ready to implement  
**Dependency:** `IConnectionsAppService` (already created)  
**Files to modify:** `ExportJobsAppService.cs`  
**Files to create:** `ExportJobConnectionValidator.cs` (optional)
