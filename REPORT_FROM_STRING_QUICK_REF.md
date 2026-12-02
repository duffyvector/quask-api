# Report Generation from String - Quick Reference

## The New Endpoint

```
POST /api/reports/generate-from-string
Content-Type: application/json
```

## Minimal Request

```json
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "csvContent": "Name,Amount\nJohn,1000\nJane,2000",
  "toEmails": "user@company.com"
}
```

## Complete Request

```json
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "csvContent": "Name,Amount,Date\nJohn,1000,2024-01-01\nJane,2000,2024-01-02",
  "contextArray": {
    "Year": "2024",
    "Department": "Sales"
  },
  "toEmails": "user1@company.com;user2@company.com",
  "ccEmails": "manager@company.com",
  "bccEmails": "archive@company.com",
  "addToMailchimp": true
}
```

## Success Response

```json
{
  "success": true,
  "message": "Report generation started. You will receive the report via email shortly.",
  "jobId": "uuid-string"
}
```

## Quick Examples

### JavaScript
```javascript
fetch('/api/reports/generate-from-string', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({
    datasetId: "550e8400-e29b-41d4-a716-446655440000",
    csvContent: "Name,Amount\nJohn,1000\nJane,2000",
    toEmails: "user@company.com"
  })
}).then(r => r.json()).then(d => console.log(d.jobId));
```

### C#
```csharp
var request = new {
    datasetId = Guid.Parse("550e8400-e29b-41d4-a716-446655440000"),
    csvContent = "Name,Amount\nJohn,1000\nJane,2000",
    toEmails = "user@company.com"
};
var response = await client.PostAsJsonAsync("/api/reports/generate-from-string", request);
```

### Python
```python
requests.post('/api/reports/generate-from-string', json={
    'datasetId': '550e8400-e29b-41d4-a716-446655440000',
    'csvContent': 'Name,Amount\nJohn,1000\nJane,2000',
    'toEmails': 'user@company.com'
})
```

### PowerShell
```powershell
$body = @{
    datasetId = '550e8400-e29b-41d4-a716-446655440000'
    csvContent = "Name,Amount`nJohn,1000`nJane,2000"
    toEmails = 'user@company.com'
} | ConvertTo-Json

Invoke-RestMethod -Uri '/api/reports/generate-from-string' -Method Post -Body $body -ContentType 'application/json'
```

## Key Differences from File Upload

| Aspect | File Upload | String Input |
|--------|-------------|--------------|
| Endpoint | `/api/reports/generate` | `/api/reports/generate-from-string` |
| Input Type | multipart/form-data (file) | application/json (body) |
| Best For | Browser uploads | API/programmatic use |
| CSV Source | Local file | Calculated/generated |

## Email Options

**Email separators:** Use semicolons (`;`) or commas (`,`)

```
toEmails: "user1@company.com;user2@company.com"     ? Semicolons
toEmails: "user1@company.com,user2@company.com"     ? Commas
toEmails: "user1@company.com; user2@company.com"    ? Spaces OK
```

## Context Variables (Optional)

Useful for template substitution in your report:

```json
{
  "contextArray": {
    "Year": "2024",
    "Month": "June",
    "Department": "Sales",
    "Region": "Northeast"
  }
}
```

`GeneratedDate` is auto-added if not provided.

## Validation Rules

- ? DatasetId must be non-empty GUID
- ? CsvContent must be non-empty string
- ? At least one email recipient (TO, CC, or BCC)
- ? Email addresses should be valid
- ? ContextArray keys/values are strings

## Common Issues & Solutions

| Issue | Solution |
|-------|----------|
| 400 Bad Request | Check datasetId and csvContent are provided |
| 401 Unauthorized | Check authorization token/permission |
| 500 Server Error | Check logs, verify dataset configuration |
| Emails not received | Check SMTP config, verify recipients |

## Best Practices

1. **CSV Format**: Include header row
   ```
   "Name,Amount\nJohn,1000\nJane,2000"  ? Good
   ```

2. **Multiline Strings**: Use proper newlines
   ```javascript
   // JavaScript: Template literals
   `Name,Amount
   John,1000
   Jane,2000`
   
   // C#: Verbatim strings
   @"Name,Amount
   John,1000
   Jane,2000"
   ```

3. **Email Lists**: Use semicolons for multiple recipients
   ```
   "user1@company.com;user2@company.com"
   ```

4. **Response Handling**: Always check `success` flag
   ```javascript
   const result = await response.json();
   if (result.success) {
       console.log('Job ID:', result.jobId);
   } else {
       console.error('Error:', result.message);
   }
   ```

## Authorization

Requires: `Pages_Datasets` permission (same as file upload endpoint)

## Build Status

? Build successful  
? Endpoint active  
? Ready to use
