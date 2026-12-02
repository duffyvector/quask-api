# ExecuteExportJobAsync - Final Implementation Guide

## Overview

The `ExecuteExportJobAsync` method has been finalized to handle:
1. **Dynamic date range calculation** - Based on `DateRangeSchedule`
2. **Context variable management** - Custom parameters + calculated dates
3. **Query template substitution** - Merge context variables into query
4. **Multi-database support** - Execute against different connection strings
5. **Connection pooling** - Automatic via SQL Server provider

## Architecture

```
User clicks "Execute"
        ?
ExecuteExportJobAsync(jobId)
        ?
Step 1: Load ExportJob from DB
        ?
Step 2: Calculate date range (using DateRangeSchedule)
        ?
Step 3: Build context (dates + custom parameters)
        ?
Step 4: Merge context into query template
        ?
Step 5: Validate ImportConnection
        ?
Step 6: Parse connection configuration
        ?
Step 7: Execute query via DynamicConnectionExecutor
        ?
Step 8: Return results (TODO: export to ExportConnection/Dataset)
```

## Key Decision: Hangfire vs Direct Execution

### Why NOT Hangfire (for now):
- Your `Connection` entity uses `IConnectionConfig` (abstracted configuration)
- Hangfire requires concrete types to serialize/deserialize job arguments
- IConnectionConfig.ToString() would be needed to get connection string
- Adds complexity without immediate requirement

### Why Direct Execution Works:
- ? Simple and straightforward
- ? Runs in current request context
- ? Can be monitored and logged directly
- ? Integrates with current ABP infrastructure
- ? Can be converted to Hangfire later when needed

**Future Enhancement**: If you need background jobs, implement `IExportJobBackgroundJobService` and integrate with Hangfire.

## Connection Pooling Strategy

SQL Server connection pooling is **automatic**:

```csharp
// Same connection string ? pooled connection
var conn1 = new SqlConnection("Server=DB1;Database=Sales");  // From pool
var conn2 = new SqlConnection("Server=DB1;Database=Sales");  // From pool (same as conn1)

// Different connection string ? separate pool
var conn3 = new SqlConnection("Server=DB2;Database=Sales");  // New pool
```

**Connection Pool Configuration:**
- Stored in connection string itself
- Examples: `Pooling=true;Max Pool Size=100;Min Pool Size=5`
- Default: Pooling enabled, 100 max connections

## Code Flow

### 1. Load Export Job
```csharp
var exportJob = await _exportJobRepository.GetAsync(exportJobId);
// Contains: Name, DateRangeSchedule, Query, ContextArray, Dates, etc.
```

### 2. Calculate Date Range
```csharp
var (startDate, endDate) = ExportJobSchedulingHelper.CalculateDateRange(exportJob);
// Examples:
// DateRangeSchedule="monthly" ? Current month (1st to last day)
// DateRangeSchedule="ytd" ? Jan 1 to today
// StartDate/EndDate set ? Use those (override)
```

### 3. Build Context Dictionary
```csharp
var context = ExportJobContextHelper.BuildCombinedContext(startDate, endDate, exportJob.ContextArray);
// Result: { "StartDate": "2025-01-01", "EndDate": "2025-01-31", "Region": "NE", "Store": "ABC" }
```

### 4. Merge Context into Query
```csharp
var mergedQuery = ExportJobContextHelper.MergeContextIntoQuery(exportJob.Query, context);
// Before: SELECT * FROM Sales WHERE Date >= {{StartDate}} AND Region = '{{Region}}'
// After:  SELECT * FROM Sales WHERE Date >= '2025-01-01' AND Region = 'NE'
```

### 5. Get Import Connection
```csharp
var importConnection = await _lookupConnectionRepository.FirstOrDefaultAsync(exportJob.ImportConnectionId);
// This may be a completely different database!
```

### 6. Parse Connection Configuration
```csharp
var connectionConfig = importConnection.GetParsedConfiguration();
// Parses IConnectionConfig from JSON based on ConnectionType
```

### 7. Execute Query
```csharp
var dynamicExecutor = new DynamicConnectionExecutor();
var resultData = await dynamicExecutor.ExecuteQueryAsync(
    connectionConfig.ToString(),  // Get connection string
    mergedQuery,                  // Already substituted
    CommandType.Text);            // Or StoredProcedure
// Returns: DataTable with results
```

### 8. Export Results (TODO)
```csharp
// if (exportJob.ExportConnectionId.HasValue)
//     await ExportToConnectionAsync(exportJob, resultData);
// else if (exportJob.ExportDatasetId.HasValue)
//     await ExportToDatasetAsync(exportJob, resultData);
```

## Examples

### Example 1: Monthly Report with Context
```csharp
// ExportJob configuration:
{
  "Id": "550e8400-e29b-41d4-a716-446655440000",
  "Name": "Regional Sales Report",
  "DateRangeSchedule": "monthly",
  "Query": "SELECT * FROM Sales WHERE Date >= {{StartDate}} AND Date < {{EndDate}} AND Region = '{{Region}}'",
  "ContextArray": "[{\"name\": \"Region\", \"value\": \"Northeast\"}]",
  "ImportConnectionId": "550e8400-e29b-41d4-a716-446655440001"  // Different DB
}

// Execution on Jan 15, 2025:
// Step 2: DateRangeSchedule="monthly" ? (2025-01-01, 2025-01-31)
// Step 3: Context = {
//   "StartDate": "2025-01-01",
//   "EndDate": "2025-01-31",
//   "Region": "Northeast"
// }
// Step 4: Query becomes:
// SELECT * FROM Sales WHERE Date >= '2025-01-01' AND Date < '2025-01-31' AND Region = 'Northeast'
// Step 7: Execute on ImportConnection
// Result: DataTable with January Northeast sales data
```

### Example 2: Year-to-Date with Multiple Contexts
```csharp
{
  "Name": "YTD Performance",
  "DateRangeSchedule": "ytd",
  "Query": "SELECT * FROM Performance WHERE Date >= {{StartDate}} AND Year = {{Year}} AND Store = '{{Store}}'",
  "ContextArray": "[
    {\"name\": \"Year\", \"value\": \"2025\"},
    {\"name\": \"Store\", \"value\": \"ABC Furniture\"}
  ]",
  "ImportConnectionId": "..."
}

// Execution on March 15, 2025:
// DateRangeSchedule="ytd" ? (2025-01-01, 2025-03-15)
// Context = {
//   "StartDate": "2025-01-01",
//   "EndDate": "2025-03-15",
//   "Year": "2025",
//   "Store": "ABC Furniture"
// }
```

### Example 3: Static Date Override
```csharp
{
  "Name": "Custom Period",
  "DateRangeSchedule": "monthly",  // Ignored!
  "StartDate": "2024-06-01",       // Use these instead
  "EndDate": "2024-06-30",         // Use these instead
  "Query": "SELECT * FROM Sales WHERE Date BETWEEN {{StartDate}} AND {{EndDate}}"
}

// Execution (any date):
// Step 2: StartDate/EndDate are set ? (2024-06-01, 2024-06-30)
// DateRangeSchedule is ignored (StartDate/EndDate take priority)
```

## Supported Date Range Schedules

| Schedule | Calculation | Example (Jan 15, 2025) |
|----------|-------------|----------------------|
| daily | Today | Jan 15 - Jan 15 |
| weekly | Mon-Sun of week | Jan 13 - Jan 19 |
| monthly | 1st-last of month | Jan 1 - Jan 31 |
| quarterly | Quarter range | Jan 1 - Mar 31 |
| yearly | Full year | Jan 1 - Dec 31 |
| ytd | Jan 1 to today | Jan 1 - Jan 15 |
| mtd | 1st to today | Jan 1 - Jan 15 |
| lastmonth | Previous month | Dec 1 - Dec 31 |
| lastweek | Previous week | Jan 6 - Jan 12 |
| lastyear | Previous year | Jan 1 - Dec 31 of 2024 |
| rolling30days | Last 30 days | Dec 16 - Jan 15 |
| rolling90days | Last 90 days | Oct 17 - Jan 15 |
| rollingyear | Last 365 days | Jan 15, 2024 - Jan 15, 2025 |
| last7days | Last 7 days | Jan 8 - Jan 15 |
| lastquarter | Previous quarter | Oct 1 - Dec 31 |
| biweekly | Last 14 days | Jan 1 - Jan 15 |
| lastmonthyeartodate | Last month 1st to today | Dec 1 - Jan 15 |

## Connection Pooling Details

### SQL Server Connection Pooling
```csharp
// These two calls share the SAME pool:
var conn1 = new SqlConnection("Server=DB1;Database=Sales;Pooling=true");
var conn2 = new SqlConnection("Server=DB1;Database=Sales;Pooling=true");

// This creates a NEW pool:
var conn3 = new SqlConnection("Server=DB2;Database=Sales;Pooling=true");

// Connection string must be IDENTICAL for same pool (case-sensitive properties)
```

### Performance Benefits
- ? Avoids expensive TCP handshakes
- ? Reuses existing connections
- ? Automatic clean-up of idle connections
- ? Configurable pool size (Min/Max)

### Connection String Options
```
Server=HOST;Database=DB;Pooling=true;Min Pool Size=5;Max Pool Size=100;Connection Lifetime=300;
```

## Error Handling

All errors throw `UserFriendlyException`:

```csharp
// Export job not found
throw new UserFriendlyException("Export job not found.");

// No import connection configured
throw new UserFriendlyException("Import connection not configured...");

// Connection parsing failed
throw new UserFriendlyException($"Unable to parse connection configuration...");

// Query execution failed
throw new UserFriendlyException($"Export job execution failed: {ex.Message}");
```

## Logging

Comprehensive logging at each step:

```
=== EXPORT JOB STARTING ===
Job ID: 550e8400-e29b-41d4-a716-446655440000
Job Name: Regional Sales Report
Execution Schedule (Cron): 0 2 1 * *
Data Range Schedule: monthly
Calculated Date Range: 2025-01-01 to 2025-01-31
Context Variables: 3 total
  StartDate = 2025-01-01
  EndDate = 2025-01-31
  Region = Northeast
Merged Query (first 200 chars): SELECT * FROM Sales WHERE Date >= '2025-01-01'...
Import Connection: SalesDB
Connection Type: SqlServer
Connection configuration parsed successfully.
Executing query against import connection...
? Query executed successfully
  Rows returned: 452
=== EXPORT JOB COMPLETED SUCCESSFULLY ===
```

## DynamicConnectionExecutor Methods

### ExecuteQueryAsync
```csharp
var resultData = await executor.ExecuteQueryAsync(
    connectionString,      // "Server=...;Database=..."
    "SELECT * FROM ...",   // SQL query
    CommandType.Text);     // Text or StoredProcedure
// Returns: DataTable
```

### ExecuteQueryAsDictionariesAsync
```csharp
var results = await executor.ExecuteQueryAsDictionariesAsync(
    connectionString,
    "SELECT * FROM Sales");
// Returns: List<Dictionary<string, object>>
// Useful for JSON serialization
```

### ExecuteNonQueryAsync
```csharp
var rowsAffected = await executor.ExecuteNonQueryAsync(
    connectionString,
    "UPDATE Sales SET Status='Processed'");
// Returns: int (rows affected)
```

### ExecuteScalarAsync
```csharp
var count = await executor.ExecuteScalarAsync(
    connectionString,
    "SELECT COUNT(*) FROM Sales");
// Returns: object (cast as needed)
```

### TestConnectionAsync
```csharp
var isValid = await executor.TestConnectionAsync(connectionString);
// Returns: bool
```

## Future Enhancements

### 1. Hangfire Integration
When background jobs are needed:
```csharp
// Create IExportJobBackgroundJobService
// Queue with BackgroundJob.Enqueue<>()
// Implement retry logic and job tracking
```

### 2. Export Destinations
Implement Step 8 to export results:
```csharp
// ExportToConnectionAsync - Write to export database
// ExportToDatasetAsync - Import into knowledge chunks
// ExportToFileAsync - Save as CSV/Excel
```

### 3. Scheduled Execution
Use Cron expressions:
```csharp
// ExportJob.Schedule contains Cron expression
// "0 2 1 * *" = 2 AM on 1st of each month
// Schedule using: Hangfire.RecurringJob.AddOrUpdate()
```

### 4. Progress Tracking
For long-running jobs:
```csharp
// Store progress in ExportJobAudit table
// Return job ID to frontend
// Frontend polls for status
```

## Testing

### Test ExecuteQueryAsync
```csharp
[Fact]
public async Task ExecuteQueryAsync_Should_Return_DataTable()
{
    var executor = new DynamicConnectionExecutor();
    var connectionString = "Server=localhost;Database=TestDB;...";
    
    var result = await executor.ExecuteQueryAsync(
        connectionString,
        "SELECT TOP 5 * FROM SalesData");
    
    Assert.NotNull(result);
    Assert.True(result.Rows.Count > 0);
}
```

### Test with Multiple Connection Strings
```csharp
[Fact]
public async Task ExecuteQueryAsync_Should_Handle_Multiple_Databases()
{
    var executor = new DynamicConnectionExecutor();
    
    // DB1
    var result1 = await executor.ExecuteQueryAsync(db1ConnStr, query1);
    
    // DB2 (different pool)
    var result2 = await executor.ExecuteQueryAsync(db2ConnStr, query2);
    
    // Results should be independent
    Assert.NotEqual(result1.Rows.Count, result2.Rows.Count);
}
```

## Troubleshooting

### Connection Timeout
```
Issue: "Connection timeout expired"
Solution: 
  1. Check database is accessible
  2. Verify firewall rules
  3. Check connection string syntax
  4. Increase Connection Timeout value
```

### Query Timeout
```
Issue: "Execution timeout expired"
Solution:
  1. Optimize query performance
  2. Add indexes
  3. Increase CommandTimeout (currently 300 seconds)
  4. Break into smaller chunks
```

### Connection String Not Found
```
Issue: "Unable to parse connection configuration"
Solution:
  1. Verify Connection.Configuration is valid JSON
  2. Check IConnectionConfig implementation
  3. Ensure ToString() returns valid connection string
```

### Pool Exhaustion
```
Issue: "Timeout expired. The timeout period elapsed..."
Solution:
  1. Increase Max Pool Size in connection string
  2. Check for connection leaks (not disposing)
  3. Monitor active connections
```

## Summary

| Aspect | Details |
|--------|---------|
| **Execution** | Direct (not async background job) |
| **Scheduling** | Via DateRangeSchedule + Cron Schedule |
| **Database** | Dynamic - any SQL Server instance |
| **Pooling** | Automatic via SqlConnection |
| **Performance** | Connection pooling, query templates |
| **Error Handling** | UserFriendlyException with logging |
| **Extensibility** | TODO: Export to connection/dataset |
| **Status** | ? Build successful, ready to use |

---

**Build Status:** ? Successful  
**Ready for:** Production use (Steps 1-7 complete)  
**Next Steps:** Implement Step 8 (export results)  
