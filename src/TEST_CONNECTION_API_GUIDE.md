# TestConnectionAsync API Endpoint - Usage Guide

## Overview

The `TestConnectionAsync` endpoint has been successfully exposed in the `IConnectionsAppService` and `ConnectionsAppService`. This allows you to validate database connections before using them in export jobs or other operations.

## API Endpoint Details

### Endpoint Information
- **Method:** POST
- **Route:** `/api/services/app/connections/testConnection`
- **Authorization:** Required (AppPermissions.Pages_Connections)
- **Content-Type:** application/json

### Request

**Input:**
```csharp
EntityDto<Guid> input
{
    Id: Guid  // The ID of the connection to test
}
```

**Example Request (PowerShell):**
```powershell
$connectionId = "550e8400-e29b-41d4-a716-446655440000"
$headers = @{
    "Authorization" = "Bearer <REDACTED>"
    "Content-Type" = "application/json"
}

$body = @{
    id = $connectionId
} | ConvertTo-Json

$response = Invoke-RestMethod `
    -Uri "http://localhost:44301/api/services/app/connections/testConnection" `
    -Method Post `
    -Headers $headers `
    -Body $body
```

**Example Request (cURL):**
```bash
curl -X POST "http://localhost:44301/api/services/app/connections/testConnection" \
  -H "Authorization: Bearer <REDACTED>" \
  -H "Content-Type: application/json" \
  -d '{"id":"550e8400-e29b-41d4-a716-446655440000"}'
```

### Response

**Success Response (200 OK):**
```json
{
  "result": {
    "isConnected": true,
    "errorMessage": null
  },
  "success": true
}
```

**Failed Connection (200 OK):**
```json
{
  "result": {
    "isConnected": false,
    "errorMessage": "Connection test failed. Unable to connect to the database. Please verify the connection string and database accessibility."
  },
  "success": true
}
```

**Error Response (400/500):**
```json
{
  "error": {
    "code": 0,
    "message": "Connection not found."
  },
  "success": false
}
```

## Response DTO: TestConnectionResultDto

```csharp
public class TestConnectionResultDto
{
    /// <summary>
    /// Indicates whether the connection test was successful.
    /// True if the connection could be opened successfully, false otherwise.
    /// </summary>
    public bool IsConnected { get; set; }

    /// <summary>
    /// Error message if the connection test failed.
    /// Null or empty if the connection was successful.
    /// </summary>
    public string ErrorMessage { get; set; }

    // Helper methods for creating results
    public static TestConnectionResultDto Success();
    public static TestConnectionResultDto Failure(string errorMessage);
}
```

## Usage Examples

### Example 1: Test Connection Before Export Job

```csharp
// In your controller or service
[HttpPost("api/export-jobs/validate-connection")]
public async Task<IActionResult> ValidateConnectionForExport(Guid connectionId)
{
    try
    {
        var result = await _connectionsAppService.TestConnectionAsync(
            new EntityDto<Guid> { Id = connectionId });

        if (!result.IsConnected)
        {
            return BadRequest(new { error = result.ErrorMessage });
        }

        return Ok(new { message = "Connection is valid" });
    }
    catch (Exception ex)
    {
        return StatusCode(500, new { error = ex.Message });
    }
}
```

### Example 2: Validate in Razor Pages

```csharp
// In your PageModel
public class ConnectionsModel : PageModel
{
    private readonly IConnectionsAppService _connectionsAppService;

    public ConnectionsModel(IConnectionsAppService connectionsAppService)
    {
        _connectionsAppService = connectionsAppService;
    }

    public async Task<IActionResult> OnPostTestConnection(Guid connectionId)
    {
        try
        {
            var result = await _connectionsAppService.TestConnectionAsync(
                new EntityDto<Guid> { Id = connectionId });

            if (!result.IsConnected)
            {
                return new JsonResult(new 
                { 
                    success = false, 
                    message = result.ErrorMessage 
                });
            }

            return new JsonResult(new 
            { 
                success = true, 
                message = "Connection test successful" 
            });
        }
        catch (Exception ex)
        {
            return new JsonResult(new 
            { 
                success = false, 
                message = ex.Message 
            });
        }
    }
}
```

### Example 3: JavaScript/Fetch

```javascript
async function testConnection(connectionId, token) {
    try {
        const response = await fetch(
            'http://localhost:44301/api/services/app/connections/testConnection',
            {
                method: 'POST',
                headers: {
                    'Authorization': `Bearer ${token}`,
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({ id: connectionId })
            }
        );

        const data = await response.json();

        if (data.result.isConnected) {
            console.log('? Connection successful');
            return true;
        } else {
            console.error('? Connection failed:', data.result.errorMessage);
            return false;
        }
    } catch (error) {
        console.error('Error:', error);
        return false;
    }
}

// Usage
const connectionId = '550e8400-e29b-41d4-a716-446655440000';
const token = 'your-jwt-token';
const isValid = await testConnection(connectionId, token);
```

### Example 4: Swagger Testing

1. Open Swagger: `http://localhost:44301/swagger/index.html`
2. Find **Connections** section
3. Click **POST /api/services/app/connections/testConnection**
4. Click **Try it out**
5. Enter connection ID in request body:
   ```json
   {
     "id": "550e8400-e29b-41d4-a716-446655440000"
   }
   ```
6. Click **Execute**

## Error Handling

### Possible Error Scenarios

| Scenario | Response | Handling |
|----------|----------|----------|
| Connection not found | `isConnected: false, errorMessage: "Connection not found."` | Verify connection ID exists |
| Invalid configuration | `isConnected: false, errorMessage: "Unable to parse connection configuration..."` | Check connection settings |
| Empty connection string | `isConnected: false, errorMessage: "Connection string is empty or invalid."` | Verify connection configuration |
| Database unreachable | `isConnected: false, errorMessage: "Connection test failed. Unable to connect..."` | Check network/firewall/credentials |
| Authentication failure | `isConnected: false, errorMessage: "Connection test error: [specific error]"` | Verify credentials in connection |
| Server error | HTTP 500 | Check application logs |
| Unauthorized | HTTP 401 | Verify authentication token |

## Implementation Details

### What the Endpoint Does

1. **Validates Input**
   - Checks that connection ID is valid (not empty)

2. **Retrieves Connection**
   - Fetches connection from database by ID
   - Returns error if not found

3. **Parses Configuration**
   - Extracts connection string from configuration
   - Returns error if parsing fails

4. **Tests Connection**
   - Uses `DynamicConnectionExecutor.TestConnectionAsync()`
   - Attempts to open a connection
   - Returns result immediately (30-second timeout)

5. **Logs Result**
   - Successful tests: Info level log
   - Failed tests: Warning level log
   - Errors: Error level log with exception details

### Authorization

The endpoint requires:
- **Permission:** `AppPermissions.Pages_Connections`
- **Authentication:** Valid JWT token
- **Tenant:** Current user's tenant (multi-tenancy aware)

## Performance Characteristics

| Metric | Value | Notes |
|--------|-------|-------|
| **Timeout** | 30 seconds | Default SqlConnection timeout |
| **Connection Pooling** | Enabled | Reuses connections |
| **Concurrency** | Unlimited | Can test multiple connections simultaneously |
| **Overhead** | Minimal | Just opens and closes connection |

## Best Practices

### ? DO

- **Test connections before critical operations**
  ```csharp
  var testResult = await _connectionsAppService.TestConnectionAsync(connectionId);
  if (testResult.IsConnected)
  {
      // Proceed with export job
  }
  ```

- **Handle failures gracefully**
  ```csharp
  if (!result.IsConnected)
  {
      showErrorNotification(result.ErrorMessage);
  }
  ```

- **Cache results temporarily** (optional)
  ```csharp
  // Test once, use for next 5 minutes
  var cachedResult = await _cache.GetOrCreateAsync(
      $"conn-test-{connectionId}",
      async () => await _connectionsAppService.TestConnectionAsync(connectionId),
      TimeSpan.FromMinutes(5)
  );
  ```

### ? DON'T

- **Call for every operation**
  - Test when creating/updating connections
  - Not before every export

- **Ignore timeout**
  - Could hang if database is unresponsive
  - 30-second timeout is reasonable

- **Retry without delay**
  - If test fails, wait before retrying
  - Database might be temporarily unavailable

## Troubleshooting

### Connection Test Always Fails

**Check these items:**
1. Connection configuration is valid JSON
2. Database server is running
3. Network connectivity exists
4. Firewall allows SQL Server port (1433 default)
5. Credentials are correct
6. Database exists and is accessible

### Test Passes but Export Fails

**Possible causes:**
1. Query syntax error (test only validates connection, not query)
2. Permission issues (connection succeeds but user lacks query permissions)
3. Table/column doesn't exist
4. Data type incompatibilities

### Timeout Errors

**Solutions:**
1. Check database responsiveness: `ping <server>`
2. Check network latency
3. Increase timeout if needed (requires code modification)
4. Check database logs for slow queries

## Files Modified/Created

| File | Type | Change |
|------|------|--------|
| `IConnectionsAppService.cs` | Modified | Added `TestConnectionAsync` method declaration |
| `ConnectionsAppService.cs` | Modified | Added `TestConnectionAsync` implementation |
| `TestConnectionResultDto.cs` | Created | New DTO for test results |

## Build Status

? **Build Successful**

The endpoint is ready to use. You may need to restart your application for hot reload to pick up the changes if it's currently running.

## Next Steps

1. **Restart your application** (if currently running)
2. **Test the endpoint** in Swagger at `/swagger/index.html`
3. **Use before export jobs** to validate connections
4. **Monitor logs** for connection test results

---

**Status:** ? Implementation Complete  
**Availability:** Ready to use  
**Authorization:** Required (AppPermissions.Pages_Connections)  
