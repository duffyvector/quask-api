# ReportsController Testing Guide

## Quick Comparison

| Method | Best For | Ease | Coverage | Speed |
|--------|----------|------|----------|-------|
| **Postman** | Manual testing, file uploads | ????? | Medium | Fast |
| **Swagger** | Quick exploration | ???? | Low | Very Fast |
| **cURL/PowerShell** | Scripting, automation | ??? | Medium | Fast |
| **Unit Tests** | Regression, CI/CD | ?? | High | Instant |
| **Integration Tests** | End-to-end | ? | Very High | Slow |

---

## 1. POSTMAN (Recommended for Manual Testing)

### Setup

1. **Download Postman**: https://www.postman.com/downloads/

2. **Create Collection**:
   - File ? New ? Collection
   - Name: "Report Agent Testing"

3. **Add Request**:
   - Click "Add Request"
   - Name: "Generate Report"
   - Method: POST
   - URL: `http://localhost:21021/api/reports/generate`

### Configure Request

**Headers Tab:**
```
Authorization: Bearer {<REDACTED>}
```

**Body Tab:**
- Select: **form-data**
- Add fields:
  ```
  Key: datasetId          Type: text      Value: {paste-your-dataset-guid}
  Key: csvFile            Type: file      Value: {select-csv-file}
  Key: contextArrayJson   Type: text      Value: {"Year":"2024","Department":"Sales"}
  ```

**Example CSV file content** (`test_data.csv`):
```csv
Name,Sales,Region,Amount
John Smith,50000,West,Q1
Jane Doe,55000,East,Q1
Bob Johnson,48000,North,Q1
Alice Brown,52000,South,Q1
```

### Test It

1. Click **Send**
2. See response (success or error details)
3. Use **Tests** tab to validate responses:

```javascript
pm.test("Status code is 200", function () {
    pm.response.to.have.status(200);
});

pm.test("Response has jobId", function () {
    var jsonData = pm.response.json();
    pm.expect(jsonData).to.have.property('jobId');
});

pm.test("Success is true", function () {
    var jsonData = pm.response.json();
    pm.expect(jsonData.success).to.equal(true);
});
```

### Save Different Scenarios

Create multiple requests for different test cases:
- ? `Generate Report - Valid`
- ? `Generate Report - No File`
- ? `Generate Report - Invalid JSON`
- ? `Generate Report - Wrong File Type`

---

## 2. SWAGGER UI (Built-in Discovery)

### Access Swagger

1. Start your application: `dotnet run`
2. Open browser: `http://localhost:21021/swagger/index.html`
3. Find **Reports** section
4. Click on POST `/api/reports/generate`
5. Click **"Try it out"**

### Test in Swagger

1. **DatasetId**: Paste your dataset GUID
2. **CsvFile**: Click "Choose File" and select CSV
3. **ContextArrayJson**: 
   ```json
   {"Year":"2024","Department":"Sales"}
   ```
4. Click **Execute**
5. View response in **Responses** section

**Pros:**
- ? Always available
- ? Auto-generated from code
- ? See request/response format

**Cons:**
- ?? File upload UI can be finicky
- ?? Can't save test scenarios
- ?? No pre-request scripts

---

## 3. POWERSHELL (Automation)

### Simple Test Script

Create file: `test-report.ps1`

```powershell
# Configuration
$baseUrl = "http://localhost:21021"
$token = "YOUR_AUTH_TOKEN"
$datasetId = "550e8400-e29b-41d4-a716-446655440000"
$csvFilePath = "C:\temp\test_data.csv"

# Headers
$headers = @{
    "Authorization" = "Bearer $token"
}

# Build form data
$contextJson = @{
    Year = "2024"
    Department = "Sales"
    ReportType = "Quarterly"
} | ConvertTo-Json

# Create multipart form data
$form = @{
    datasetId = $datasetId
    csvFile = Get-Item -Path $csvFilePath
    contextArrayJson = $contextJson
}

# Send request
try {
    Write-Host "Sending request to $baseUrl/api/reports/generate..."
    
    $response = Invoke-RestMethod `
        -Uri "$baseUrl/api/reports/generate" `
        -Method Post `
        -Form $form `
        -Headers $headers `
        -ErrorAction Stop
    
    Write-Host "? Success!" -ForegroundColor Green
    Write-Host "Response: $($response | ConvertTo-Json)"
    Write-Host "JobId: $($response.jobId)"
}
catch {
    Write-Host "? Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "Response: $($_.ErrorDetails.Message)"
}
```

### Run Script

```powershell
.\test-report.ps1
```

### Advanced Script with Error Handling

```powershell
function Test-ReportGeneration {
    param(
        [string]$DatasetId,
        [string]$CsvFilePath,
        [hashtable]$Context = @{}
    )
    
    $baseUrl = "http://localhost:21021"
    $token = "<REDACTED>"
    
    # Validate
    if (-not (Test-Path $CsvFilePath)) {
        Write-Error "CSV file not found: $CsvFilePath"
        return
    }
    
    # Convert context to JSON
    $contextJson = $Context | ConvertTo-Json
    
    # Build request
    $form = @{
        datasetId = $DatasetId
        csvFile = Get-Item -Path $CsvFilePath
        contextArrayJson = $contextJson
    }
    
    $headers = @{
        "Authorization" = "Bearer $token"
    }
    
    # Send
    $response = Invoke-RestMethod `
        -Uri "$baseUrl/api/reports/generate" `
        -Method Post `
        -Form $form `
        -Headers $headers
    
    return $response
}

# Usage
$result = Test-ReportGeneration `
    -DatasetId "550e8400-e29b-41d4-a716-446655440000" `
    -CsvFilePath "C:\temp\test_data.csv" `
    -Context @{ Year="2024"; Department="Sales" }

Write-Host "Job ID: $($result.jobId)"
```

---

## 4. UNIT TESTS (CI/CD Integration)

See `ReportsControllerTests.cs` for complete test class.

### Run Tests

```bash
# Run all tests
dotnet test

# Run specific test
dotnet test --filter "GenerateReport_WithValidInput_ReturnsOkResult"

# Run with verbose output
dotnet test --verbosity=detailed

# Run and generate coverage report
dotnet test /p:CollectCoverage=true
```

### Test Coverage

The test suite includes:
- ? Valid input scenarios
- ? CSV parsing
- ? Context merging
- ? Error handling
- ? Edge cases (empty files, invalid JSON, etc.)

### Example Test Run

```
ReportsControllerTests
  ? GenerateReport_WithValidInput_ReturnsOkResult (45ms)
  ? GenerateReport_WithValidCsvData_ParsesContextArrayCorrectly (32ms)
  ? GenerateReport_WithoutContextArray_UsesEmptyDictionary (28ms)
  ? GenerateReport_WithLargeCsvFile_HandlesCorrectly (156ms)
  ? GenerateReport_WithNullRequest_ReturnsBadRequest (12ms)
  ? GenerateReport_WithEmptyDatasetId_ReturnsBadRequest (15ms)
  ? GenerateReport_WithNoCsvFile_ReturnsBadRequest (18ms)
  ? GenerateReport_WithNonCsvFile_ReturnsBadRequest (20ms)
  ? GenerateReport_WithEmptyCsvFile_ReturnsBadRequest (16ms)
  ? GenerateReport_WhenServiceThrowsUserFriendlyException_ReturnsBadRequest (42ms)
  ? GenerateReport_WhenServiceThrowsUnexpectedException_ReturnsServerError (35ms)
  ? GenerateReport_WithInvalidJsonContextArray_ContinuesWithEmptyContext (38ms)
  ? GetReportStatus_WithValidJobId_ReturnsStatus (8ms)
  ? GetReportStatus_WithNullJobId_ReturnsBadRequest (5ms)
  ? GetReportStatus_WithEmptyJobId_ReturnsBadRequest (6ms)

Total: 15 tests, all passed (562ms)
```

---

## 5. CURL (Command Line)

### Simple Test

```bash
curl -X POST http://localhost:21021/api/reports/generate \
  -H "Authorization: Bearer <REDACTED>" \
  -F "datasetId=550e8400-e29b-41d4-a716-446655440000" \
  -F "csvFile=@C:\temp\test_data.csv" \
  -F 'contextArrayJson={"Year":"2024","Department":"Sales"}'
```

### With Pretty Output

```bash
curl -X POST http://localhost:21021/api/reports/generate \
  -H "Authorization: Bearer <REDACTED>" \
  -F "datasetId=550e8400-e29b-41d4-a716-446655440000" \
  -F "csvFile=@test_data.csv" \
  -F 'contextArrayJson={"Year":"2024"}' \
  | jq .
```

---

## Testing Scenarios

### Scenario 1: Happy Path ?

**Input:**
- Valid Dataset GUID
- Valid CSV file with headers and data
- Context variables provided

**Expected:**
- ? 200 OK
- ? success = true
- ? jobId returned

**Test:**
```
POST /api/reports/generate
Form Data:
  datasetId: 550e8400-e29b-41d4-a716-446655440000
  csvFile: test_data.csv
  contextArrayJson: {"Year":"2024"}
```

### Scenario 2: Missing File ?

**Input:**
- Valid Dataset GUID
- No CSV file

**Expected:**
- ? 400 Bad Request
- ? message: "CSV file is required"

**Test:**
```
POST /api/reports/generate
Form Data:
  datasetId: 550e8400-e29b-41d4-a716-446655440000
  csvFile: (empty)
```

### Scenario 3: Invalid Context JSON ??

**Input:**
- Valid Dataset GUID
- Valid CSV file
- Invalid JSON context

**Expected:**
- ? 200 OK (continues with empty context)
- ? success = true

**Test:**
```
POST /api/reports/generate
Form Data:
  datasetId: 550e8400-e29b-41d4-a716-446655440000
  csvFile: test_data.csv
  contextArrayJson: { invalid json }
```

### Scenario 4: Large File ??

**Input:**
- Large CSV (1MB+, 10K+ rows)

**Expected:**
- ? 200 OK
- ? Successfully processes

**Test:**
Use `GenerateLargeCsv()` helper from test class

### Scenario 5: Wrong File Type ?

**Input:**
- GUID valid
- .txt file instead of .csv

**Expected:**
- ? 400 Bad Request
- ? message: "Only CSV files are allowed"

---

## Recommended Testing Strategy

### For Development
1. **Quick iteration**: Use **Postman**
2. **Verify behavior**: Run **unit tests**
3. **Before commit**: Run full test suite

### For CI/CD
1. **Automated tests**: Run **unit tests** in pipeline
2. **Integration tests**: Run in staging environment
3. **Load tests**: Test with large CSV files

### For Production
1. **Smoke tests**: Quick health checks
2. **Monitoring**: Watch error logs
3. **Performance**: Monitor job processing time

---

## Troubleshooting

### "401 Unauthorized"
- ? Token expired or invalid
- ? Get fresh token from auth endpoint

### "400 Bad Request - DatasetId is required"
- ? DatasetId is Guid.Empty
- ? Use actual dataset GUID

### "400 Bad Request - CSV file is required"
- ? csvFile field missing
- ? Add csvFile form field with file

### "400 Bad Request - Only CSV files are allowed"
- ? File extension is not .csv
- ? Rename file to .csv or choose CSV file

### "500 Internal Server Error"
- ? Server error, check logs
- ? Check application log files

---

## Summary

**Best Overall Approach:**
1. **Start with Postman** for manual testing
2. **Use Unit Tests** for regression testing
3. **Automate with PowerShell** for CI/CD
4. **Monitor with Swagger** for quick reference

Choose based on your needs:
- ?? Quick validation? ? **Postman**
- ?? Learning API? ? **Swagger**
- ?? Automation? ? **Unit Tests**
- ? Scripting? ? **PowerShell/cURL**
