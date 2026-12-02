# TestConnectionAsync - Quick Reference

## TL;DR - Test a Connection in 30 Seconds

### Via Swagger
```
1. Open: http://localhost:44301/swagger/index.html
2. Find: POST /api/services/app/connections/testConnection
3. Click: Try it out
4. Enter: {"id":"YOUR_CONNECTION_GUID"}
5. Execute
```

### Via PowerShell
```powershell
$connectionId = "550e8400-e29b-41d4-a716-446655440000"
$token = "YOUR_JWT_TOKEN"

$response = Invoke-RestMethod `
    -Uri "http://localhost:44301/api/services/app/connections/testConnection" `
    -Method Post `
    -Headers @{ "Authorization" = "Bearer $token" } `
    -ContentType "application/json" `
    -Body (@{ id = $connectionId } | ConvertTo-Json)

if ($response.result.isConnected) {
    Write-Host "? Connection successful"
} else {
    Write-Host "? Connection failed: $($response.result.errorMessage)"
}
```

### Via Curl
```bash
curl -X POST "http://localhost:44301/api/services/app/connections/testConnection" \
  -H "Authorization: Bearer <REDACTED>" \
  -H "Content-Type: application/json" \
  -d '{"id":"550e8400-e29b-41d4-a716-446655440000"}'
```

---

## Response Format

### Success
```json
{
  "result": {
    "isConnected": true,
    "errorMessage": null
  }
}
```

### Failure
```json
{
  "result": {
    "isConnected": false,
    "errorMessage": "Connection test failed. Unable to connect to the database."
  }
}
```

---

## Common Status Codes

| Code | Meaning |
|------|---------|
| 200 | Test completed (check `isConnected` field) |
| 400 | Bad request (invalid input) |
| 401 | Unauthorized (invalid token) |
| 404 | Connection not found |
| 500 | Server error |

---

## In Your Application

### Razor Page
```csharp
public async Task<IActionResult> OnPostTestConnection(Guid connectionId)
{
    var result = await _connectionsAppService.TestConnectionAsync(
        new EntityDto<Guid> { Id = connectionId });
    
    return new JsonResult(new { 
        success = result.IsConnected,
        message = result.ErrorMessage ?? "Connection successful"
    });
}
```

### Controller
```csharp
[HttpPost("validate-connection")]
public async Task<IActionResult> ValidateConnection(Guid connectionId)
{
    var result = await _connectionsAppService.TestConnectionAsync(
        new EntityDto<Guid> { Id = connectionId });
    
    if (!result.IsConnected)
        return BadRequest(result.ErrorMessage);
    
    return Ok("Connection valid");
}
```

### Before Export Job
```csharp
// Validate connection before executing export
var testResult = await _connectionsAppService.TestConnectionAsync(
    new EntityDto<Guid> { Id = importConnection.Id });

if (!testResult.IsConnected)
    throw new UserFriendlyException($"Connection test failed: {testResult.ErrorMessage}");

// Proceed with export job
await _exportJobsAppService.ExecuteExportJobAsync(exportJobId);
```

---

## What It Validates

? Connection string is valid  
? Database server is accessible  
? Network connectivity works  
? Credentials are correct  
? Database is online  
? Connection pooling is available  

? Does NOT validate: Query syntax, table permissions, specific query execution

---

## Files Changed

- ? `IConnectionsAppService.cs` - Added interface method
- ? `ConnectionsAppService.cs` - Added implementation
- ? `TestConnectionResultDto.cs` - Created new DTO

---

## Build Status

? **Complete** - Ready to use

**Note:** If app is running, restart to pick up changes (hot reload may work)

---

**Full documentation:** See `TEST_CONNECTION_API_GUIDE.md`
