# ?? START HERE: Testing Your ReportsController

## ?? Quick Start (Choose One)

### ?? **Fastest Way (30 seconds)**
```bash
dotnet test --filter "ReportsControllerTests"
```
? Runs all 15 tests  
? See pass/fail immediately  
? No setup needed

---

### ?? **Best Manual Testing (2 minutes)**

**Step 1: Download Postman**
- Go to: https://www.postman.com/download/
- Install and launch

**Step 2: Import Collection**
- File ? Import
- Choose: `postman_collection_reports_api.json`
- Click Import

**Step 3: Configure Variables**
In Postman, go to **Collections ? Report Agent API Testing**
- Edit collection variables:
  - `auth_token`: Paste your JWT token
  - `dataset_id`: Paste your Report dataset GUID
  - `base_url`: `http://localhost:21021` (already set)

**Step 4: Run Test**
- Select request: **"Generate Report - Valid"**
- Click **Send**
- See response immediately

---

### ?? **Instant Web Testing (Immediate)**

**Step 1: Start your app**
```bash
dotnet run
```

**Step 2: Open Swagger**
- Go to: `http://localhost:21021/swagger/index.html`
- Find: **POST /api/reports/generate**
- Click: **Try it out**

**Step 3: Fill Form**
- `datasetId`: Your Report dataset GUID
- `csvFile`: Upload `test/sample_report_data.csv`
- `contextArrayJson`: `{"Year":"2024"}`

**Step 4: Execute**
- Click **Execute**
- See response below

---

## ?? What You're Testing

| Component | What to Test | File |
|-----------|-------------|------|
| **Controller** | File upload, validation, response | ReportsController.cs |
| **Request** | CSV file, context JSON | GenerateReportRequest |
| **Service Call** | Enqueues background job | IDatasetsAppService |
| **Error Handling** | Invalid input, exceptions | Error responses |

---

## ?? Test Scenarios

### ? Scenario 1: Happy Path (Should Succeed)
```
Input:
  - datasetId: Valid GUID
  - csvFile: CSV file with headers + data
  - contextArrayJson: {"Year":"2024"}

Expected Output:
  Status: 200 OK
  {
    "success": true,
    "message": "Report generation started...",
    "jobId": "550e8400-..."
  }
```

**How to Test in Postman:**
1. Click "Generate Report - Valid"
2. Send
3. ? Should see 200 OK

---

### ? Scenario 2: Missing File (Should Fail)
```
Input:
  - datasetId: Valid GUID
  - csvFile: (empty)
  - contextArrayJson: (any)

Expected Output:
  Status: 400 Bad Request
  {
    "success": false,
    "message": "CSV file is required."
  }
```

**How to Test in Postman:**
1. Click "Generate Report - No File"
2. Send
3. ? Should see 400 Bad Request

---

### ?? Scenario 3: Invalid JSON (Should Continue)
```
Input:
  - datasetId: Valid GUID
  - csvFile: Valid CSV
  - contextArrayJson: { invalid }

Expected Output:
  Status: 200 OK (continues with empty context)
  {
    "success": true,
    "message": "Report generation started...",
    "jobId": "550e8400-..."
  }
```

**How to Test in Postman:**
1. Click "Generate Report - Invalid JSON Context"
2. Send
3. ? Should see 200 OK (graceful fallback)

---

## ?? Understanding Unit Tests

**File**: `test/vectorapp.Tests/Web/Controllers/ReportsControllerTests.cs`

**What Each Test Does:**

```csharp
// Test 1: Happy path
GenerateReport_WithValidInput_ReturnsOkResult()
  ? Sends valid request ? Expects 200 OK

// Test 2: Context parsing
GenerateReport_WithValidCsvData_ParsesContextArrayCorrectly()
  ? Sends JSON context ? Verifies parsing

// Test 3: Empty context
GenerateReport_WithoutContextArray_UsesEmptyDictionary()
  ? No context ? Uses empty dict

// Test 4: Large files
GenerateReport_WithLargeCsvFile_HandlesCorrectly()
  ? 10,000 rows ? Should work

// Test 5: Error cases
GenerateReport_WithNullRequest_ReturnsBadRequest()
  ? Null input ? 400 Bad Request

// Test 6: File validation
GenerateReport_WithNoCsvFile_ReturnsBadRequest()
  ? No file ? 400 Bad Request

// ... and 9 more tests
```

---

## ?? Expected Test Results

### Running Unit Tests
```
$ dotnet test --filter "ReportsControllerTests"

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

Test Run Successful.
Total tests: 15. Passed: 15. Failed: 0.
Total time: 562ms
```

---

## ?? Common Issues & Quick Fixes

### Issue: "401 Unauthorized"
```
? Problem: Invalid or expired token

? Fix Step 1: Get new token
   POST http://localhost:21021/api/TokenAuth/Authenticate
   Body: {"userNameOrEmail":"admin","password":"123qwe"}

? Fix Step 2: Copy token from response

? Fix Step 3: Update Postman variable {{auth_token}}
   In Postman: Collections ? Variables ? auth_token ? paste token

? Fix Step 4: Try again
```

### Issue: "DatasetId is required"
```
? Problem: DatasetId is Guid.Empty or missing

? Fix: Get your Report dataset ID
   1. Open your app
   2. Go to Configuration ? Datasets
   3. Find dataset with AgentType = Report
   4. Copy its ID
   5. Paste in Postman {{dataset_id}} variable
```

### Issue: "CSV file is required"
```
? Problem: CsvFile form field is missing or empty

? Fix in Postman:
   1. Click "Generate Report - Valid"
   2. Body ? form-data
   3. Find "csvFile" row
   4. Click "Choose Files"
   5. Select test/sample_report_data.csv
   6. Try again
```

### Issue: Tests won't run
```
? Problem: NuGet packages not installed

? Fix: Restore packages
   dotnet restore
   dotnet test --filter "ReportsControllerTests"
```

---

## ?? Pre-Test Checklist

Before testing, make sure you have:

- [ ] **Application Running**
  ```bash
  cd src/vectorapp.Web.Host
  dotnet run
  ```

- [ ] **Valid JWT Token**
  - Get from auth endpoint or UI login
  - Should look like: `eyJhbGc...`

- [ ] **Dataset ID for Report Agent**
  ```sql
  SELECT Id FROM Datasets WHERE AgentType = 'Report'
  ```
  - Should look like: `550e8400-e29b-41d4-a716-446655440000`

- [ ] **CSV File Ready**
  - Location: `test/sample_report_data.csv`
  - Or create your own CSV with headers

- [ ] **Postman Installed**
  - Download from: https://www.postman.com/download/
  - Or use Swagger if you prefer

---

## ?? Do This Now (Choose One)

### Option A: Run Unit Tests (Recommended)
```bash
# From project root
dotnet test --filter "ReportsControllerTests"

# Expected: All 15 tests pass in ~500ms
```

### Option B: Use Postman
```
1. Download Postman
2. Import postman_collection_reports_api.json
3. Set auth_token and dataset_id variables
4. Click "Send" on any test
5. See response immediately
```

### Option C: Use Swagger
```
1. Start app: dotnet run
2. Open: http://localhost:21021/swagger/index.html
3. Find: POST /api/reports/generate
4. Click: "Try it out"
5. Fill in values
6. Click: "Execute"
```

---

## ?? What Happens Next

### If Tests Pass ?
```
? Your controller works correctly
? File upload works
? Context merging works
? Error handling works
? Ready for deployment
```

### If Tests Fail ?
```
1. Check error message
2. Look at "Common Issues" section above
3. Fix the issue
4. Run tests again
5. Check application logs: src/vectorapp.Web.Host/logs/
```

---

## ?? Learn More

### Quick Read (5 min)
- `TESTING_QUICK_REFERENCE.md`

### Detailed Guide (20 min)
- `TESTING_GUIDE_REPORTS_CONTROLLER.md`

### Full Summary
- `TESTING_SUMMARY.md`

---

## ? Success Criteria

? You've tested the controller successfully if:

1. **Unit Tests Pass**
   ```
   dotnet test shows: Test Run Successful
   ```

2. **Postman Works**
   ```
   "Generate Report - Valid" returns 200 OK
   Response includes jobId
   ```

3. **Swagger Works**
   ```
   Can upload file and see response
   Response shows jobId
   ```

---

## ?? Next Step

**Pick one and go:**

1. **Fastest**: Run `dotnet test --filter "ReportsControllerTests"`
2. **Best**: Import Postman collection (2 min setup)
3. **Easiest**: Open Swagger UI (instant)

**Then:** Read `TESTING_QUICK_REFERENCE.md` for more info

---

**You're ready to test! ??**
