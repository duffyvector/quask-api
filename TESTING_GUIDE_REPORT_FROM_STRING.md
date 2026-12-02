# Report Generation from String - Testing Guide

## Quick Test with cURL

### Basic Test (Minimal Request)

```bash
curl -X POST http://localhost:21021/api/reports/generate-from-string \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <REDACTED>" \
  -d '{
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "csvContent": "Name,Amount\nJohn,1000\nJane,2000",
    "toEmails": "user@company.com"
  }'
```

### Complete Test (All Options)

```bash
curl -X POST http://localhost:21021/api/reports/generate-from-string \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <REDACTED>" \
  -d '{
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "csvContent": "Name,Amount,Date\nJohn,1000,2024-01-01\nJane,2000,2024-01-02\nBob,1500,2024-01-03",
    "contextArray": {
      "Year": "2024",
      "Month": "January",
      "Department": "Sales",
      "Region": "Northeast"
    },
    "toEmails": "user1@company.com;user2@company.com",
    "ccEmails": "manager@company.com",
    "bccEmails": "archive@company.com",
    "addToMailchimp": true
  }'
```

### Save Response to File

```bash
curl -X POST http://localhost:21021/api/reports/generate-from-string \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <REDACTED>" \
  -d @report_request.json \
  -o response.json
```

## Test Files

### `report_request.json`

```json
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "csvContent": "Name,Amount,Date\nJohn,1000,2024-01-01\nJane,2000,2024-01-02",
  "contextArray": {
    "Year": "2024",
    "Department": "Sales"
  },
  "toEmails": "user@company.com"
}
```

## Testing Scenarios

### Scenario 1: Simple Report (No Email)

```bash
curl -X POST http://localhost:21021/api/reports/generate-from-string \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <REDACTED>" \
  -d '{
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "csvContent": "Product,Q1,Q2,Q3,Q4\nWidget,100,150,200,250\nGadget,50,75,100,125"
  }'
```

### Scenario 2: Report with Context

```bash
curl -X POST http://localhost:21021/api/reports/generate-from-string \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <REDACTED>" \
  -d '{
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "csvContent": "Department,Revenue,Expenses\nSales,100000,30000\nMarketing,50000,20000",
    "contextArray": {
      "Year": "2024",
      "Period": "Annual"
    },
    "toEmails": "finance@company.com"
  }'
```

### Scenario 3: Multiple Recipients with MailChimp

```bash
curl -X POST http://localhost:21021/api/reports/generate-from-string \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <REDACTED>" \
  -d '{
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "csvContent": "Date,Count,Value\n2024-01-01,10,1000\n2024-01-02,15,1500",
    "toEmails": "user1@company.com;user2@company.com;user3@company.com",
    "ccEmails": "manager@company.com",
    "bccEmails": "archive@company.com",
    "addToMailchimp": true
  }'
```

### Scenario 4: Large CSV Data

```bash
curl -X POST http://localhost:21021/api/reports/generate-from-string \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <REDACTED>" \
  -d '{
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "csvContent": "ID,Name,Email,City,State,Country\n1,John Doe,john@example.com,New York,NY,USA\n2,Jane Smith,jane@example.com,Los Angeles,CA,USA\n3,Bob Johnson,bob@example.com,Chicago,IL,USA\n4,Alice Williams,alice@example.com,Houston,TX,USA\n5,Charlie Brown,charlie@example.com,Phoenix,AZ,USA",
    "toEmails": "recipient@company.com"
  }'
```

## Error Testing

### Missing DatasetId

```bash
curl -X POST http://localhost:21021/api/reports/generate-from-string \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <REDACTED>" \
  -d '{
    "csvContent": "Name,Amount\nJohn,1000",
    "toEmails": "user@company.com"
  }'
```

Expected Response:
```json
{
  "success": false,
  "message": "DatasetId is required."
}
```

### Missing CSV Content

```bash
curl -X POST http://localhost:21021/api/reports/generate-from-string \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <REDACTED>" \
  -d '{
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "toEmails": "user@company.com"
  }'
```

Expected Response:
```json
{
  "success": false,
  "message": "CSV content is required."
}
```

### Invalid JSON

```bash
curl -X POST http://localhost:21021/api/reports/generate-from-string \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <REDACTED>" \
  -d 'invalid json'
```

Expected Response: 400 Bad Request

### Missing Authorization

```bash
curl -X POST http://localhost:21021/api/reports/generate-from-string \
  -H "Content-Type: application/json" \
  -d '{
    "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    "csvContent": "Name,Amount\nJohn,1000",
    "toEmails": "user@company.com"
  }'
```

Expected Response: 401 Unauthorized

## PowerShell Testing Script

Save as `test-report-endpoint.ps1`:

```powershell
param(
    [string]$BaseUrl = "http://localhost:21021",
    [string]$Token = "",
    [string]$DatasetId = "550e8400-e29b-41d4-a716-446655440000",
    [string]$Email = "test@company.com"
)

function Test-ReportEndpoint {
    param(
        [string]$Name,
        [object]$Request
    )
    
    Write-Host "`n=== Test: $Name ===" -ForegroundColor Cyan
    
    $headers = @{
        "Content-Type" = "application/json"
        "Authorization" = "Bearer $Token"
    }
    
    try {
        $response = Invoke-RestMethod `
            -Uri "$BaseUrl/api/reports/generate-from-string" `
            -Method Post `
            -Headers $headers `
            -Body ($Request | ConvertTo-Json)
        
        Write-Host "? Success" -ForegroundColor Green
        Write-Host "Job ID: $($response.jobId)"
        Write-Host "Message: $($response.message)"
        return $true
    }
    catch {
        Write-Host "? Error" -ForegroundColor Red
        Write-Host $_.Exception.Message
        return $false
    }
}

# Test 1: Minimal Request
$test1 = @{
    datasetId = $DatasetId
    csvContent = "Name,Amount`nJohn,1000`nJane,2000"
    toEmails = $Email
}
Test-ReportEndpoint "Minimal Request" $test1

# Test 2: With Context Variables
$test2 = @{
    datasetId = $DatasetId
    csvContent = "Name,Amount,Date`nJohn,1000,2024-01-01`nJane,2000,2024-01-02"
    contextArray = @{
        Year = "2024"
        Department = "Sales"
    }
    toEmails = $Email
}
Test-ReportEndpoint "With Context" $test2

# Test 3: Multiple Recipients
$test3 = @{
    datasetId = $DatasetId
    csvContent = "Name,Amount`nJohn,1000`nJane,2000"
    toEmails = "user1@company.com;user2@company.com"
    ccEmails = "manager@company.com"
    bccEmails = "archive@company.com"
}
Test-ReportEndpoint "Multiple Recipients" $test3

# Test 4: Missing Required Field (should fail)
$test4 = @{
    csvContent = "Name,Amount`nJohn,1000"
    toEmails = $Email
}
Test-ReportEndpoint "Missing DatasetId (Expected Failure)" $test4

Write-Host "`n=== Testing Complete ===" -ForegroundColor Green
```

Run the script:
```powershell
.\test-report-endpoint.ps1 -Token "your_token" -Email "recipient@company.com"
```

## Postman Collection

### Import JSON

```json
{
  "info": {
    "name": "Report Generation from String",
    "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"
  },
  "item": [
    {
      "name": "Generate Report - Minimal",
      "request": {
        "method": "POST",
        "header": [
          {
            "key": "Content-Type",
            "value": "application/json"
          },
          {
            "key": "Authorization",
            "value": "Bearer {{token}}"
          }
        ],
        "body": {
          "mode": "raw",
          "raw": "{\n  \"datasetId\": \"550e8400-e29b-41d4-a716-446655440000\",\n  \"csvContent\": \"Name,Amount\\nJohn,1000\\nJane,2000\",\n  \"toEmails\": \"user@company.com\"\n}"
        },
        "url": {
          "raw": "{{baseUrl}}/api/reports/generate-from-string",
          "host": ["{{baseUrl}}"],
          "path": ["api", "reports", "generate-from-string"]
        }
      }
    },
    {
      "name": "Generate Report - Complete",
      "request": {
        "method": "POST",
        "header": [
          {
            "key": "Content-Type",
            "value": "application/json"
          },
          {
            "key": "Authorization",
            "value": "Bearer {{token}}"
          }
        ],
        "body": {
          "mode": "raw",
          "raw": "{\n  \"datasetId\": \"550e8400-e29b-41d4-a716-446655440000\",\n  \"csvContent\": \"Name,Amount,Date\\nJohn,1000,2024-01-01\\nJane,2000,2024-01-02\",\n  \"contextArray\": {\n    \"Year\": \"2024\",\n    \"Department\": \"Sales\"\n  },\n  \"toEmails\": \"user1@company.com;user2@company.com\",\n  \"ccEmails\": \"manager@company.com\",\n  \"bccEmails\": \"archive@company.com\",\n  \"addToMailchimp\": true\n}"
        },
        "url": {
          "raw": "{{baseUrl}}/api/reports/generate-from-string",
          "host": ["{{baseUrl}}"],
          "path": ["api", "reports", "generate-from-string"]
        }
      }
    }
  ],
  "variable": [
    {
      "key": "baseUrl",
      "value": "http://localhost:21021"
    },
    {
      "key": "token",
      "value": ""
    }
  ]
}
```

## Success Indicators

When testing, look for:
- ? HTTP 200 status code
- ? Response contains `"success": true`
- ? Response contains `"jobId"` (valid GUID)
- ? Response contains helpful message
- ? Logs show processing steps

## Common Test Values

### Sample DatasetId
```
550e8400-e29b-41d4-a716-446655440000
```

### Sample CSV Data
```
Name,Amount,Date
John,1000,2024-01-01
Jane,2000,2024-01-02
Bob,1500,2024-01-03
```

### Sample Context
```json
{
  "Year": "2024",
  "Month": "January",
  "Department": "Sales",
  "Region": "Northeast"
}
```

## Troubleshooting

| Issue | Solution |
|-------|----------|
| 401 Unauthorized | Check token, ensure user has `Pages_Datasets` permission |
| 400 Bad Request | Check required fields (datasetId, csvContent) |
| CSV not processing | Ensure proper newline characters (`\n`) |
| Emails not sent | Check SMTP configuration |
| No response | Check network connectivity to localhost:21021 |

## Summary

? Use cURL for quick tests  
? Use PowerShell script for automated testing  
? Use Postman for interactive testing  
? Check logs for processing details  
? Verify job ID in response  
