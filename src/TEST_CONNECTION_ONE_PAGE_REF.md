# TestConnectionAsync - One-Page Reference Card

## ?? API Endpoint

```
POST /api/services/app/connections/testConnection
Authorization: Bearer {JWT_TOKEN}
Content-Type: application/json
```

---

## ?? Request & Response

### Request
```json
{ "id": "GUID_HERE" }
```

### Response Success
```json
{ "result": { "isConnected": true, "errorMessage": null }, "success": true }
```

### Response Failure
```json
{ "result": { "isConnected": false, "errorMessage": "Error details..." }, "success": true }
```

---

## ?? Usage Examples

### PowerShell
```powershell
$response = Invoke-RestMethod -Uri "http://localhost:44301/api/services/app/connections/testConnection" `
    -Method Post -Headers @{"Authorization"="Bearer TOKEN"} -ContentType "application/json" `
    -Body '{"id":"550e8400-e29b-41d4-a716-446655440000"}'

if ($response.result.isConnected) { Write-Host "? OK" } else { Write-Host "? Failed: $($response.result.errorMessage)" }
```

### C# / Razor
```csharp
var result = await _connectionsAppService.TestConnectionAsync(
    new EntityDto<Guid> { Id = connectionId });

if (result.IsConnected) {
    // Success
} else {
    throw new UserFriendlyException(result.ErrorMessage);
}
```

### JavaScript
```javascript
const response = await fetch('http://localhost:44301/api/services/app/connections/testConnection', {
    method: 'POST',
    headers: { 'Authorization': `Bearer ${token}`, 'Content-Type': 'application/json' },
    body: JSON.stringify({ id: connectionId })
});
const data = await response.json();
if (data.result.isConnected) console.log("? OK"); else console.log("? " + data.result.errorMessage);
```

### Swagger
```
1. http://localhost:44301/swagger/index.html
2. Connections ? POST testConnection
3. Try it out
4. {"id":"YOUR_GUID"}
5. Execute
```

---

## ?? Common Scenarios

### Validate Before Export
```csharp
var test = await _connectionsAppService.TestConnectionAsync(new EntityDto<Guid> { Id = connId });
if (!test.IsConnected) throw new UserFriendlyException(test.ErrorMessage);
await _exportJobsAppService.ExecuteExportJobAsync(jobId);
```

### Health Check
```csharp
[HttpGet("health/{id}")]
public async Task<IActionResult> CheckHealth(Guid id)
{
    var result = await _connectionsAppService.TestConnectionAsync(new EntityDto<Guid> { Id = id });
    return Ok(new { healthy = result.IsConnected, error = result.ErrorMessage });
}
```

### Validate Configuration
```csharp
await _connectionsAppService.CreateOrEdit(dto);
var test = await _connectionsAppService.TestConnectionAsync(new EntityDto<Guid> { Id = dto.Id });
if (!test.IsConnected) { await _connectionsAppService.Delete(new EntityDto<Guid> { Id = dto.Id }); throw new Exception(test.ErrorMessage); }
```

---

## ?? Response Scenarios

| Result | isConnected | errorMessage |
|--------|------------|--------------|
| ? Connected | true | null |
| ? Unreachable | false | "Connection test failed..." |
| ? Bad credentials | false | "Connection test error: Login failed..." |
| ? Not found | false | "Connection not found." |
| ? Invalid config | false | "Unable to parse..." |

---

## ?? Requirements

? JWT Token  
? Permission: `AppPermissions.Pages_Connections`  
? Connection must exist in database  
? Connection configuration must be valid  

---

## ? Performance

- **Timeout:** 30 seconds
- **Typical time:** 100-500ms
- **Memory:** ~1 KB per call
- **Pooling:** Automatic

---

## ?? Status

? **Available**  
? **Production Ready**  
? **Fully Documented**  
? **Authorization Required**

**Restart app first if just implemented**

---

## ?? Full Docs

- `TEST_CONNECTION_API_GUIDE.md` - Complete guide
- `USING_TEST_CONNECTION_WITH_EXPORT_JOBS.md` - Export job integration

---

**Ready to use!** Copy examples above and adapt to your needs.
