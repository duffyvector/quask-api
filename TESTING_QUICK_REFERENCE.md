# ReportsController Testing - Quick Reference

## ?? TL;DR - Testing Methods Ranked

| Priority | Method | Command/Link | Time to Setup |
|----------|--------|-------------|----------------|
| ?? **1st** | **Postman** | Import `postman_collection_reports_api.json` | 2 min |
| ?? **2nd** | **Unit Tests** | `dotnet test` | 1 sec |
| ?? **3rd** | **Swagger** | `http://localhost:21021/swagger/index.html` | instant |
| **4th** | **PowerShell** | `.\test-report.ps1` | 3 min |

---

## ?? Quick Setup Checklist

### Prerequisites
- [ ] Application running (`dotnet run`)
- [ ] Valid JWT token
- [ ] Dataset GUID for Report agent
- [ ] Sample CSV file

### Get Your Values
```powershell
# Get auth token
$token = "<REDACTED>"

# Get dataset ID from database
SELECT Id FROM Datasets WHERE AgentType = 'Report' LIMIT 1

# Or from UI - Dataset edit page URL
# http://localhost:4200/app/configuration/datasets/edit/{DATASET_ID}
```

---

## ?? Testing Methods - Side by Side

### ? **Method 1: Postman (BEST)**

**Setup:**
```
1. Import: postman_collection_reports_api.json
2. Set variables:
   - base_url: http://localhost:21021
   - auth_token: YOUR_TOKEN
   - dataset_id: YOUR_DATASET_ID
3. Click "Generate Report - Valid"
4. Click "Send"
```

**What You'll See:**
```
? Status: 200 OK
? Response:
{
  "success": true,
  "message": "Report generation started",
  "jobId": "550e8400-e29b-41d4-a716-446655440001"
}
```

**Advantages:**
- ? Handles file uploads perfectly
- ? Save multiple test scenarios
- ? Pre-request scripts for auth
- ? Automated tests (assertions)
- ? Beautiful UI

---

### ? **Method 2: Unit Tests (RECOMMENDED)**

**Setup:**
```bash
cd test/vectorapp.Tests
dotnet test --filter "ReportsControllerTests"
```

**What You'll See:**
```
ReportsControllerTests
  ? GenerateReport_WithValidInput_ReturnsOkResult (45ms)
  ? GenerateReport_WithValidCsvData_ParsesContextArrayCorrectly (32ms)
  ? GenerateReport_WithoutContextArray_UsesEmptyDictionary (28ms)
  ... 15 tests total, all passed ?
```

**Test Coverage:**
- ? Happy paths
- ? Error cases
- ? Edge cases (empty files, invalid JSON)
- ? Context parsing
- ? File validation

**Advantages:**
- ? Runs in seconds
- ? No manual setup needed
- ? CI/CD friendly
- ? Catches regressions

---

### ? **Method 3: Swagger UI**

**Setup:**
```
1. Start app: dotnet run
2. Open: http://localhost:21021/swagger/index.html
3. Find: POST /api/reports/generate
4. Click: "Try it out"
5. Fill fields:
   - datasetId: {GUID}
   - csvFile: (choose file)
   - contextArrayJson: {"Year":"2024"}
6. Click: "Execute"
```

**Advantages:**
- ? Always available
- ? Auto-generated documentation
- ? Quick discovery

**Disadvantages:**
- ?? File upload UI limited
- ?? Can't save tests

---

### ? **Method 4: PowerShell Script**

**Setup:**
```powershell
# 1. Create test script
$scriptContent = @'
$baseUrl = "http://localhost:21021"
$token = "YOUR_TOKEN"
$datasetId = "YOUR_GUID"
$csvFile = "C:\temp\sample_report_data.csv"

$headers = @{ "Authorization" = "Bearer $token" }
$form = @{
    datasetId = $datasetId
    csvFile = Get-Item -Path $csvFile
    contextArrayJson = '{"Year":"2024"}'
}

$response = Invoke-RestMethod `
    -Uri "$baseUrl/api/reports/generate" `
    -Method Post `
    -Form $form `
    -Headers $headers

Write-Host "JobId: $($response.jobId)"
'@

# 2. Save and run
$scriptContent | Out-File test-report.ps1
.\test-report.ps1
```

**Advantages:**
- ? Automation friendly
- ? CI/CD integration
- ? Error handling

---

## ?? Test Scenarios

### ? Scenario 1: Happy Path

```
POST /api/reports/generate
Headers: Authorization: Bearer TOKEN
Body (form-data):
  datasetId: 550e8400-e29b-41d4-a716-446655440000
  csvFile: sample_report_data.csv
  contextArrayJson: {"Year":"2024","Department":"Sales"}

Expected: 200 OK, success=true, jobId returned
```

### ? Scenario 2: Missing File

```
POST /api/reports/generate
Body (form-data):
  datasetId: 550e8400-e29b-41d4-a716-446655440000

Expected: 400 Bad Request, message="CSV file is required"
```

### ?? Scenario 3: Invalid JSON Context

```
POST /api/reports/generate
Body (form-data):
  datasetId: 550e8400-e29b-41d4-a716-446655440000
  csvFile: sample_report_data.csv
  contextArrayJson: { invalid }

Expected: 200 OK (continues with empty context)
```

### ? Scenario 4: Wrong File Type

```
POST /api/reports/generate
Body (form-data):
  csvFile: document.txt

Expected: 400 Bad Request, message="Only CSV files are allowed"
```

---

## ?? Performance Expectations

| Operation | Expected Time | Status |
|-----------|---------------|--------|
| File upload (1MB) | < 100ms | ? |
| CSV parsing (1000 rows) | < 50ms | ? |
| Context merging | < 10ms | ? |
| Background job enqueue | < 50ms | ? |
| **Total request** | **< 300ms** | ? |

---

## ?? Common Issues & Fixes

### "401 Unauthorized"
```
? Problem: Token is expired or invalid
? Solution: Get fresh token from auth endpoint

# Get new token (replace with actual auth endpoint)
curl -X POST http://localhost:21021/api/TokenAuth/Authenticate \
  -H "Content-Type: application/json" \
  -d '{"userNameOrEmail":"admin","password":"123qwe"}'
```

### "400 Bad Request - DatasetId is required"
```
? Problem: DatasetId is Guid.Empty
? Solution: Use actual dataset GUID

# Get your dataset IDs
SELECT Id, Name FROM Datasets WHERE AgentType = 'Report'
```

### "400 Bad Request - Only CSV files are allowed"
```
? Problem: File extension isn't .csv
? Solution: Ensure file is named *.csv

# Rename file
Rename-Item -Path "document.txt" -NewName "data.csv"
```

### "500 Internal Server Error"
```
? Problem: Server error
? Solution: Check application logs

# View logs
tail -f log/*.log
```

---

## ?? Test Files

| File | Location | Purpose |
|------|----------|---------|
| Unit tests | `test/vectorapp.Tests/Web/Controllers/ReportsControllerTests.cs` | Automated regression testing |
| Test CSV | `test/sample_report_data.csv` | Sample data for testing |
| Postman collection | `postman_collection_reports_api.json` | Pre-configured API tests |

---

## ?? Recommended Workflow

### Local Development
```
1. Update code
2. Run unit tests (dotnet test)
3. Manual test in Postman
4. Commit
```

### Before Deployment
```
1. Run full test suite (dotnet test)
2. Integration tests (if available)
3. Performance test with large CSV
4. Deploy
```

### Production Monitoring
```
1. Check error logs
2. Monitor job processing times
3. Set up alerts for failures
```

---

## ?? Example CSV for Testing

**File: `test/sample_report_data.csv`**
```csv
Name,Sales,Region,Q1_Target,Q1_Actual
John Smith,50000,West,45000,50000
Jane Doe,55000,East,52000,55000
Bob Johnson,48000,North,46000,48000
Alice Brown,52000,South,50000,52000
```

**Usage:**
```
1. Save file
2. Use in Postman: Body ? form-data ? csvFile ? Choose file
3. Or in PowerShell: Get-Item -Path "test/sample_report_data.csv"
```

---

## ? Best Practices

### ? DO
- ? Test with real CSV files
- ? Include context variables
- ? Test error cases
- ? Automate with unit tests
- ? Monitor in production

### ? DON'T
- ? Use Swagger for file uploads (use Postman)
- ? Skip error testing
- ? Assume large files work (test with 10MB+)
- ? Ignore invalid JSON (test edge cases)

---

## ?? Status Codes Reference

| Code | Meaning | Example |
|------|---------|---------|
| **200** | ? Success | Report job enqueued |
| **400** | ? Bad request | Missing file, invalid GUID |
| **401** | ? Unauthorized | Invalid/expired token |
| **500** | ? Server error | AI API failure, DB error |

---

## ?? Quick Links

- **API Documentation**: `http://localhost:21021/swagger/index.html`
- **Controller Code**: `src/vectorapp.Web.Host/Controllers/ReportsController.cs`
- **Test Class**: `test/vectorapp.Tests/Web/Controllers/ReportsControllerTests.cs`
- **Sample Data**: `test/sample_report_data.csv`
- **Postman Collection**: `postman_collection_reports_api.json`

---

## ?? Next Steps

1. **Import Postman collection** ? 2 min setup
2. **Update variables** (token, dataset ID)
3. **Run tests** ? See responses
4. **Review test cases** ? Understand coverage
5. **Run unit tests** ? `dotnet test`
6. **Integrate with CI/CD** ? Automate testing

---

**Happy Testing! ??**
