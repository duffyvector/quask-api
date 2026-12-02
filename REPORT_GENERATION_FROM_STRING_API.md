# Report Generation from String API

## Overview

A new API endpoint has been created to generate reports from CSV content provided as a **JSON string input** instead of a file upload. This is useful for scenarios where:

- CSV is generated programmatically
- CSV comes from a database query
- CSV is received from another API
- You need to avoid file upload handling
- You want a cleaner JSON request body

## Endpoint Details

### URL
```
POST /api/reports/generate-from-string
```

### Authorization
Requires: `Pages_Datasets` permission (same as file upload endpoint)

### Content-Type
```
application/json
```

## Request Body Format

```json
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "csvContent": "Name,Amount,Date\nJohn,1000,2024-01-01\nJane,2000,2024-01-02",
  "contextArray": {
    "Year": "2024",
    "Department": "Sales",
    "ReportDate": "2024-06-30"
  },
  "toEmails": "user1@company.com;user2@company.com",
  "ccEmails": "manager@company.com",
  "bccEmails": "archive@company.com",
  "addToMailchimp": false
}
```

### Request Properties

| Property | Type | Required | Description |
|----------|------|----------|-------------|
| `datasetId` | UUID/GUID | ? | ID of the Report agent dataset |
| `csvContent` | string | ? | CSV content as a string with newline characters |
| `contextArray` | object | ? | Dictionary of context variables for template substitution |
| `toEmails` | string | ? | Semicolon or comma-separated TO email addresses |
| `ccEmails` | string | ? | Semicolon or comma-separated CC email addresses |
| `bccEmails` | string | ? | Semicolon or comma-separated BCC email addresses |
| `addToMailchimp` | boolean | ? | Add all recipients to MailChimp list (default: false) |

## Response Format

### Success Response (200 OK)
```json
{
  "success": true,
  "message": "Report generation started. You will receive the report via email shortly.",
  "jobId": "550e8400-e29b-41d4-a716-446655440000"
}
```

### Error Response (400 Bad Request)
```json
{
  "success": false,
  "message": "CSV content is required."
}
```

### Server Error Response (500 Internal Server Error)
```json
{
  "success": false,
  "message": "An unexpected error occurred while processing your report.",
  "error": "Detailed error message"
}
```

## Usage Examples

### JavaScript/TypeScript (Fetch)

```javascript
const request = {
  datasetId: "550e8400-e29b-41d4-a716-446655440000",
  csvContent: `Name,Amount,Date
John,1000,2024-01-01
Jane,2000,2024-01-02
Bob,1500,2024-01-03`,
  contextArray: {
    Year: "2024",
    Department: "Sales",
    Region: "Northeast"
  },
  toEmails: "user1@company.com;user2@company.com",
  ccEmails: "manager@company.com",
  addToMailchimp: true
};

const response = await fetch('/api/reports/generate-from-string', {
  method: 'POST',
  headers: {
    'Content-Type': 'application/json',
    'Authorization': `Bearer ${accessToken}`
  },
  body: JSON.stringify(request)
});

const result = await response.json();
console.log('Job ID:', result.jobId);
console.log('Message:', result.message);
```

### C# / .NET (HttpClient)

```csharp
var request = new
{
    datasetId = Guid.Parse("550e8400-e29b-41d4-a716-446655440000"),
    csvContent = @"Name,Amount,Date
John,1000,2024-01-01
Jane,2000,2024-01-02
Bob,1500,2024-01-03",
    contextArray = new
    {
        Year = "2024",
        Department = "Sales",
        Region = "Northeast"
    },
    toEmails = "user1@company.com;user2@company.com",
    ccEmails = "manager@company.com",
    addToMailchimp = true
};

using (var httpClient = new HttpClient())
{
    httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");
    
    var json = JsonSerializer.Serialize(request);
    var content = new StringContent(json, Encoding.UTF8, "application/json");
    
    var response = await httpClient.PostAsync(
        "http://localhost:21021/api/reports/generate-from-string",
        content
    );
    
    var resultJson = await response.Content.ReadAsStringAsync();
    var result = JsonSerializer.Deserialize<ReportResponse>(resultJson);
    
    Console.WriteLine($"Job ID: {result.JobId}");
    Console.WriteLine($"Message: {result.Message}");
}
```

### Python (Requests)

```python
import requests
import json

request_data = {
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "csvContent": """Name,Amount,Date
John,1000,2024-01-01
Jane,2000,2024-01-02
Bob,1500,2024-01-03""",
    "contextArray": {
        "Year": "2024",
        "Department": "Sales",
        "Region": "Northeast"
    },
    "toEmails": "user1@company.com;user2@company.com",
    "ccEmails": "manager@company.com",
    "addToMailchimp": True
}

headers = {
    "Content-Type": "application/json",
    "Authorization": f"Bearer {access_token}"
}

response = requests.post(
    "http://localhost:21021/api/reports/generate-from-string",
    headers=headers,
    json=request_data
)

result = response.json()
print(f"Job ID: {result['jobId']}")
print(f"Message: {result['message']}")
```

### PowerShell

```powershell
$request = @{
    datasetId = "550e8400-e29b-41d4-a716-446655440000"
    csvContent = @"
Name,Amount,Date
John,1000,2024-01-01
Jane,2000,2024-01-02
Bob,1500,2024-01-03
"@
    contextArray = @{
        Year = "2024"
        Department = "Sales"
        Region = "Northeast"
    }
    toEmails = "user1@company.com;user2@company.com"
    ccEmails = "manager@company.com"
    addToMailchimp = $true
}

$json = $request | ConvertTo-Json
$headers = @{
    "Content-Type" = "application/json"
    "Authorization" = "Bearer $accessToken"
}

$response = Invoke-RestMethod `
    -Uri "http://localhost:21021/api/reports/generate-from-string" `
    -Method Post `
    -Headers $headers `
    -Body $json

Write-Host "Job ID: $($response.jobId)"
Write-Host "Message: $($response.message)"
```

## CSV Content Format

The CSV content should be provided as a string with newline characters (`\n`) to separate rows:

```
Name,Amount,Date
John,1000,2024-01-01
Jane,2000,2024-01-02
```

**Note:** In most languages, you can use:
- **JavaScript**: Template literals with backticks: `` `line1\nline2\nline3` ``
- **C#**: Verbatim strings: `@"line1\nline2\nline3"` or regular strings: `"line1\\nline2\\nline3"`
- **Python**: Triple-quoted strings: `"""line1\nline2\nline3"""`

## Context Variables

Context variables are used for template substitution in your report template. Common variables include:

| Variable | Example | Purpose |
|----------|---------|---------|
| `Year` | `2024` | Report year |
| `Month` | `June` | Report month |
| `Department` | `Sales` | Department name |
| `Region` | `Northeast` | Geographic region |
| `Period` | `Q2 2024` | Reporting period |
| `GeneratedDate` | `2024-06-30 14:30:00` | Auto-generated timestamp |

**Note:** If `GeneratedDate` is not provided, it will be automatically added with the current date/time.

## Email Recipients

### TO Emails (Required Recipients)
- Email addresses that will receive the report
- Separated by semicolons or commas
- Example: `"user1@company.com;user2@company.com"`

### CC Emails (Carbon Copy)
- People to notify about the report
- Separated by semicolons or commas
- Example: `"manager@company.com"`

### BCC Emails (Blind Carbon Copy)
- Hidden recipients
- Separated by semicolons or commas
- Example: `"archive@company.com"`

### MailChimp Integration
When `addToMailchimp` is `true`, all unique email addresses from TO, CC, and BCC will be added to your MailChimp mailing list (if configured).

## Comparison: File Upload vs String Input

### File Upload Endpoint (`POST /api/reports/generate`)
```
? Large files handled efficiently
? File streaming support
? Browser-native file selection
? Requires form-data encoding
? More complex client code
? File size limits may apply
```

### String Input Endpoint (`POST /api/reports/generate-from-string`)
```
? Clean JSON request format
? Easy to generate CSV programmatically
? Works well with APIs and databases
? No file handling needed
? Entire CSV must fit in request body
? Large CSVs may hit request size limits
```

## Use Cases

### 1. Database Query Report
```csharp
// Generate report from database query results
var rows = await dbContext.SalesData
    .Where(x => x.Year == 2024)
    .Select(x => new { x.Name, x.Amount, x.Date })
    .ToListAsync();

var csv = "Name,Amount,Date\n" + string.Join("\n", 
    rows.Select(r => $"{r.Name},{r.Amount},{r.Date:yyyy-MM-dd}")
);

var request = new {
    datasetId = datasetId,
    csvContent = csv,
    toEmails = "recipient@company.com"
};
```

### 2. API Integration
```javascript
// Generate report from external API data
const apiResponse = await fetch('https://api.example.com/sales-data');
const data = await apiResponse.json();

const csvRows = [['Name', 'Amount', 'Date'], ...data.rows];
const csvContent = csvRows.map(row => row.join(',')).join('\n');

const request = {
    datasetId: "550e8400-e29b-41d4-a716-446655440000",
    csvContent: csvContent,
    toEmails: "recipient@company.com"
};
```

### 3. Dynamic CSV Generation
```python
# Generate report from calculated data
import csv
import io

output = io.StringIO()
writer = csv.writer(output)
writer.writerow(['Product', 'Q1', 'Q2', 'Q3', 'Q4'])
for product in products:
    writer.writerow([
        product.name,
        product.q1_sales,
        product.q2_sales,
        product.q3_sales,
        product.q4_sales
    ])

csv_content = output.getvalue()

request_data = {
    "datasetId": dataset_id,
    "csvContent": csv_content,
    "toEmails": "recipient@company.com"
}
```

## Error Handling

### Common Errors

| Error | Cause | Solution |
|-------|-------|----------|
| `DatasetId is required` | Missing or empty datasetId | Provide valid UUID/GUID |
| `CSV content is required` | Missing or empty csvContent | Provide CSV content string |
| `An unexpected error occurred` | Server-side error | Check logs for details |

### Validation

The endpoint validates:
1. ? DatasetId is not empty
2. ? CsvContent is not empty
3. ? Email addresses have valid format (if provided)
4. ? ContextArray is valid dictionary (if provided)

## Rate Limiting & Quotas

Same as file upload endpoint:
- Maximum concurrent report generation jobs: Configurable
- Maximum CSV content size: Depends on request body limit (default ~100MB)
- Email delivery: Subject to SMTP server limits

## Comparison with Original Endpoint

| Feature | Original (`/api/reports/generate`) | New (`/api/reports/generate-from-string`) |
|---------|-------------------------------------|-------------------------------------------|
| **Input** | File upload | JSON body |
| **Content-Type** | multipart/form-data | application/json |
| **CSV Source** | File system | String/JSON |
| **Request Structure** | FormData | JSON object |
| **Use Case** | Browser uploads | API/programmatic |
| **CSV Size** | Supports very large files | Limited by request body |
| **Processing** | Same backend | Same backend |

## Summary

? **New endpoint created**: `POST /api/reports/generate-from-string`  
? **Input format**: JSON with CSV as string  
? **Same features**: Context variables, email delivery, MailChimp integration  
? **Authorization**: Required (`Pages_Datasets` permission)  
? **Build status**: Successful  

Use this endpoint whenever you need to generate reports from programmatically created CSV content!
