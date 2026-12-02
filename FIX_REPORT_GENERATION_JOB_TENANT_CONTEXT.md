# ?? ReportGenerationJob - Tenant Context Fix

## Problem Analysis

The `ReportGenerationJob` was failing because:

1. **Missing UnitOfWork Context**: Background jobs run outside the HTTP request context
2. **No Active Tenant**: When the job executed, `_unitOfWorkManager.Current` was `null` because no UnitOfWork was active
3. **Repository Filter Failure**: The `_datasetRepository` uses tenant filtering (from ABP), so without an active tenant context, it couldn't find the dataset

### Error Flow:
```
1. POST /api/reports/generate ? TenantId = 1 (from HTTP request)
2. Job queued with TenantId = 1
3. Background job executes (no HTTP context)
4. _unitOfWorkManager.Current is null
5. Can't set TenantId(1)
6. Repository queries filter by null TenantId
7. Dataset not found ? Job fails
```

---

## Solution: Create UnitOfWork in Background Job

**The Fix:** Explicitly create a UnitOfWork with the tenant context before accessing the repository.

### What Changed:

**BEFORE:**
```csharp
public override void Execute(ReportGenerationJobArgs args)
{
    try
    {
        // This doesn't work - Current is null in background job
        if (args.TenantId.HasValue)
        {
            _unitOfWorkManager.Current?.SetTenantId(args.TenantId);  // ? Current is null
        }

        var dataset = _datasetRepository.FirstOrDefault(args.DatasetId);  // ? Tenant context lost
        // ... rest of code
    }
}
```

**AFTER:**
```csharp
public override void Execute(ReportGenerationJobArgs args)
{
    try
    {
        // Create a new UnitOfWork scope
        using (var uow = _unitOfWorkManager.Begin())  // ? New scope created
        {
            // Now Current exists and we can set tenant
            if (args.TenantId.HasValue)
            {
                _unitOfWorkManager.Current.SetTenantId(args.TenantId);  // ? Works now
            }

            var dataset = _datasetRepository.FirstOrDefault(args.DatasetId);  // ? Tenant context active
            
            // ... rest of code
            
            uow.Complete();  // ? Commit the UoW
        }
    }
}
```

---

## How It Works

### UnitOfWork Scope Management

```
Background Job Thread
?
?? _unitOfWorkManager.Begin() 
?  ?? Creates new IUnitOfWork instance
?     ?? Assigns to _unitOfWorkManager.Current
?
?? _unitOfWorkManager.Current.SetTenantId(1)
?  ?? Sets tenant filter for all queries in this scope
?
?? _datasetRepository.FirstOrDefault(datasetId)
?  ?? Queries with TenantId = 1 in WHERE clause
?  ?? ? Finds the dataset!
?
?? uow.Complete()
   ?? Commits all changes
   ?? Disposes the UnitOfWork scope
```

### Key Points

1. **`using` Statement**: Ensures UnitOfWork is disposed even if exception occurs
2. **`SetTenantId` After Begin**: Must set tenant ID after UoW is created
3. **`uow.Complete()`**: Commits the transaction (required for database changes)
4. **Multi-Tenant Filtering**: ABP automatically filters queries by TenantId when set

---

## Additional Improvements in the Fix

| Improvement | Benefit |
|-------------|---------|
| Better logging with TenantId | Easier debugging and monitoring |
| Dataset name in logs | Understand which dataset was processed |
| AgentType validation | Verify dataset configuration early |
| Proper UoW disposal | Prevents connection leaks |

---

## Testing the Fix

### Before Testing
Ensure you've:
- ? Rebuilt the application
- ? Restarted the server
- ? Created a Report dataset (AgentType = 'Report')
- ? Configured dataset with SystemPrompt, EmailCC, EmailSubject

### To Test

1. **POST to generate report** in Swagger:
```
POST /api/reports/generate
- datasetId: Your Report dataset GUID
- csvFile: test/sample_report_data.csv
```

2. **Check logs** for success messages:
```
INFO: ReportGenerationJob starting for dataset {guid}, TenantId={tenantId}
INFO: Found dataset '...' with AgentType 'Report'
INFO: ReportGenerationJob completed successfully for dataset {guid}
```

3. **Verify email sent** to the configured EmailCC address

---

## Related Issues This Fixes

This same fix should be applied to any other background jobs that:
- Run in multi-tenant environment
- Need to access repositories
- Lose HTTP request context

Example: If you have other jobs like:
- `ImportExcelJob`
- `ExportToCSVJob`
- `SendEmailNotificationJob`

Apply the same pattern:
```csharp
using (var uow = _unitOfWorkManager.Begin())
{
    if (tenantId.HasValue)
    {
        _unitOfWorkManager.Current.SetTenantId(tenantId);
    }
    
    // Your job logic here
    
    uow.Complete();
}
```

---

## Architecture Context

```
ReportsController (HTTP Request)
    ?
    AbpSession has TenantId = 1
    ?
DatasetsAppService.GenerateReportWithFileAsync
    ?
    _backgroundJobManager.EnqueueAsync(jobArgs)
        ?? TenantId = 1 (saved in jobArgs)
        ?? Job scheduled
    ?
    HTTP Response: 200 OK, JobId returned
    ?
[Background Thread - Later]
    ?
ReportGenerationJob.Execute(jobArgs)
    ?? AbpSession = null (no HTTP request)
    ?? _unitOfWorkManager.Current = null (no scope)
    ?? Create new UoW: using (var uow = _unitOfWorkManager.Begin())
    ?  ?? _unitOfWorkManager.Current = new UnitOfWork
    ?? Set TenantId from jobArgs
    ?  ?? Current.SetTenantId(1) ? Now works
    ?? Query repository
    ?  ?? WHERE TenantId = 1 ? Finds data
    ?? Process report
        ?? uow.Complete()
```

---

## Deployment Notes

- ? **Backward Compatible**: No breaking changes to APIs or database
- ? **No Migration Needed**: No database schema changes
- ? **Hot Reload Compatible**: Can hot reload in development
- ? **Production Ready**: Safe to deploy immediately

---

## Summary

| Aspect | Details |
|--------|---------|
| **Problem** | Background job lost tenant context, couldn't find dataset |
| **Root Cause** | No active UnitOfWork in background thread |
| **Solution** | Explicitly create UoW scope and set tenant context |
| **Code Change** | 1 file modified: `ReportGenerationJob.cs` |
| **Lines Changed** | ~40 lines (entire Execute method) |
| **Build Status** | ? Successful |
| **Testing** | Use Swagger to test /api/reports/generate |

---

**The fix ensures that background jobs maintain proper tenant context and can access multi-tenant data correctly.** ??
