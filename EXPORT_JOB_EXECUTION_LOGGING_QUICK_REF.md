# Export Job Execution Logging - Quick Reference

## What Was Added

**Table**: `ExportJobExecutions` with complete execution tracking

## Key Features

| Feature | Description |
|---------|-------------|
| **Status Tracking** | Running ? Success/Failed |
| **Performance Metrics** | Duration, rows processed, rows exported |
| **Error Logging** | Full error messages captured |
| **Multi-Tenant** | Isolated by TenantId |
| **Automatic** | Logged without code changes needed |

## Usage in Code

### Access Execution History
```csharp
// Inject repository
private readonly IRepository<ExportJobExecution, Guid> _executionRepository;

// Query recent executions
var recent = await _executionRepository.GetAll()
    .Where(e => e.Status == "Success")
    .OrderByDescending(e => e.ExecutedAt)
    .Take(10)
    .ToListAsync();
```

### Get Statistics
```csharp
// Success rate
var successCount = await _executionRepository.GetAll()
    .CountAsync(e => e.Status == "Success");

var failureCount = await _executionRepository.GetAll()
    .CountAsync(e => e.Status == "Failed");

var successRate = (decimal)successCount / (successCount + failureCount) * 100;
```

### Find Slow Jobs
```csharp
var slowJobs = await _executionRepository.GetAll()
    .Where(e => e.DurationMillisectonds > 300000) // > 5 minutes
    .OrderByDescending(e => e.DurationMillisectonds)
    .ToListAsync();
```

## Database Queries

### View All Executions
```sql
SELECT * FROM ExportJobExecutions 
ORDER BY ExecutedAt DESC
```

### Failed Exports
```sql
SELECT * FROM ExportJobExecutions 
WHERE Status = 'Failed'
ORDER BY ExecutedAt DESC
```

### Performance Report
```sql
SELECT 
    ej.Name,
    COUNT(*) as Executions,
    SUM(CASE WHEN Status='Success' THEN 1 ELSE 0 END) as Successful,
    SUM(CASE WHEN Status='Failed' THEN 1 ELSE 0 END) as Failed,
    AVG(DurationMillisectonds)/1000.0 as AvgDurationSec,
    AVG(RowsProcessed) as AvgRows
FROM ExportJobExecutions ee
JOIN ExportJobs ej ON ee.ExportJobId = ej.Id
GROUP BY ej.Name
ORDER BY ej.Name
```

## Automatic Logging

Every time `ExecuteExportJobAsync()` runs:

1. **Start**: Creates execution record with Status="Running"
2. **Process**: Updates RowsProcessed and RowsExported
3. **Complete**: 
   - Success: Status="Success", stores DurationMillisectonds
   - Failure: Status="Failed", stores ErrorMessage and DurationMillisectonds

**No additional code required!**

## API Endpoints

### Get Executions
```
GET /api/export-job-executions
GET /api/export-job-executions?maxResultCount=50&skipCount=0
```

### Filter by Status
```
GET /api/export-job-executions?statusFilter=Failed
```

### Export to Excel
```
GET /api/export-job-executions/GetExportJobExecutionsToExcel
```

## Viewing Results

### In Database
```sql
SELECT TOP 20 
    Id, ExportJobId, Status, ExecutedAt, 
    CompletedAt, DurationMillisectonds, 
    RowsProcessed, RowsExported, ErrorMessage
FROM ExportJobExecutions
ORDER BY ExecutedAt DESC
```

### In Application
1. Navigate to: Configuration > Export Job Executions
2. Filter by status, date range, or job name
3. View detailed execution information
4. Export to Excel for analysis

## Build Status

? **Build Successful** - Ready to use immediately!

## Implementation Notes

- Uses AspNetZero Power Tools generated code
- Fully integrated with existing export job system
- No breaking changes to existing functionality
- Backwards compatible with all current exports
- Multi-tenant aware
- Automatic cleanup via audit trails

## Troubleshooting

**Q: Where are execution logs stored?**
A: In the `ExportJobExecutions` table in your database

**Q: Can I delete old executions?**
A: Yes, via `ExportJobExecutionsAppService` or direct DB cleanup

**Q: How long are logs kept?**
A: Until manually deleted - consider archiving old records

**Q: Why is execution duration showing as 0?**
A: Check that `CompletedAt` is being set properly (should be automatic)

---

**Status**: ? Ready for Production
