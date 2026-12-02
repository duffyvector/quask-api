# ReportsController Testing Guide - Best Approach for You

## ?? Your Question: "What's the Best Way to Test?"

Based on your Razor Pages ASP.NET project with .NET 9, here's my recommendation:

---

## ?? **Recommended: Use Swagger First** ?????

Since you mentioned you were planning to use Swagger, **that's actually a great choice!**

### Why Swagger is Perfect for You:

? **Built-in** - No additional tools needed  
? **Auto-generated** - From your controller attributes  
? **File upload support** - Works with multipart/form-data  
? **Beautiful UI** - Easy to see endpoints  
? **Test immediately** - No setup required  

### How to Test in Swagger:

**Step 1: Start Your Application**
```bash
dotnet run
```

**Step 2: Open Swagger UI**
```
http://localhost:21021/swagger/index.html
```

**Step 3: Find the Endpoint**
- Scroll to: **Reports** section
- Find: **POST /api/reports/generate**
- Click: **Try it out**

**Step 4: Fill in the Form**

| Field | Value | Example |
|-------|-------|---------|
| **datasetId** | Your Report dataset GUID | `550e8400-e29b-41d4-a716-446655440000` |
| **csvFile** | Click "Choose Files" | `test/sample_report_data.csv` |
| **contextArrayJson** | JSON object as text | `{"Year":"2024","Department":"Sales"}` |

**Step 5: Execute**
- Click **Execute** button
- See response immediately below

**Example Success Response:**
```json
{
  "success": true,
  "message": "Report generation started. You will receive the report via email shortly.",
  "jobId": "550e8400-e29b-41d4-a716-446655440001"
}
```

---

## ?? Testing Strategy (3-Step Approach)

### **Step 1: Manual Testing (Immediate)**
Use **Swagger UI** to verify:
- ? File upload works
- ? CSV is accepted
- ? Response is successful
- ? JobId is returned

### **Step 2: Error Testing (Next)**
Test these scenarios in Swagger:

**Missing File:**
```
Don't fill csvFile field ? Click Execute
Expected: 400 Bad Request, message = "CSV file is required"
```

**Wrong File Type:**
```
Upload .txt file instead of .csv ? Click Execute
Expected: 400 Bad Request, message = "Only CSV files are allowed"
```

**Invalid Context JSON:**
```
contextArrayJson = "{ invalid }"  ? Click Execute
Expected: 200 OK (graceful fallback)
```

### **Step 3: Automated Testing (CI/CD)**
Later, add unit tests to your pipeline:
```bash
dotnet test
```

---

## ?? Complete Testing Scenarios

### Scenario 1: ? Valid Input
**In Swagger:**
```
POST /api/reports/generate

Body (form-data):
  datasetId: Your dataset GUID
  csvFile: test/sample_report_data.csv
  contextArrayJson: {"Year":"2024"}

Expected: 200 OK
Response: {"success": true, "jobId": "..."}
```

### Scenario 2: ? Missing CSV File
**In Swagger:**
```
POST /api/reports/generate

Body (form-data):
  datasetId: Your dataset GUID
  contextArrayJson: {"Year":"2024"}
  (csvFile not provided)

Expected: 400 Bad Request
Response: {"success": false, "message": "CSV file is required"}
```

### Scenario 3: ? Empty CSV File
**In Swagger:**
```
Upload empty file

Expected: 400 Bad Request
Response: {"success": false, "message": "CSV file is empty"}
```

### Scenario 4: ? Wrong File Extension
**In Swagger:**
```
Upload document.pdf or document.txt

Expected: 400 Bad Request
Response: {"success": false, "message": "Only CSV files are allowed"}
```

### Scenario 5: ?? Invalid JSON Context
**In Swagger:**
```
contextArrayJson: { this is not json }

Expected: 200 OK (continues with empty context)
Response: {"success": true, "jobId": "..."}
```

### Scenario 6: ? Large CSV File
**In Swagger:**
```
Upload large CSV (1MB+, 10K rows)

Expected: 200 OK
Response: {"success": true, "jobId": "..."}
```

---

## ?? Quick Start with Sample Data

### Sample CSV File: `test/sample_report_data.csv`

```csv
Name,Sales,Region,Q1_Target,Q1_Actual,Q2_Target,Q2_Actual
John Smith,50000,West,45000,50000,48000,52000
Jane Doe,55000,East,52000,55000,54000,58000
Bob Johnson,48000,North,46000,48000,47000,51000
Alice Brown,52000,South,50000,52000,51000,55000
Charlie Davis,47000,West,45000,47000,46000,49000
Diana Evans,51000,East,50000,51000,52000,55000
Edward Garcia,49000,North,48000,49000,49000,52000
Fiona Harris,53000,South,52000,53000,53000,56000
```

**To Test:**
1. Save as `sample_report_data.csv`
2. In Swagger: csvFile ? Choose file ? Select saved CSV
3. Execute

---

## ?? Swagger Tips & Tricks

### How to Get Your Dataset GUID:
```sql
-- In your database
SELECT Id, Name, AgentType FROM Datasets WHERE AgentType = 'Report'

-- Should show something like:
-- Id: 550e8400-e29b-41d4-a716-446655440000
-- Name: My Report Dataset
-- AgentType: Report
```

### How to Check Response Status:
- **Green 200** = Success ?
- **Red 4xx** = Client error (your input) ?
- **Red 5xx** = Server error ??

### How to Copy Response:
1. In response section
2. Right-click on response
3. Select "Copy"
4. Paste for documentation

### How to See Full Headers:
- Click **Headers** tab in response
- See content-type, status, etc.

---

## ?? What Happens After You Click "Execute"

### Behind the Scenes:

**1. Controller receives request** (ReportsController.cs)
```
? Validates datasetId (not Guid.Empty)
? Validates csvFile exists and is not empty
? Validates file extension is .csv
```

**2. Reads CSV file** (ReportsController.cs)
```
? Copies file to memory
? Gets bytes of content
```

**3. Parses context JSON** (ReportsController.cs)
```
? Deserializes JSON string to Dictionary
? If JSON invalid, continues with empty dict
```

**4. Calls service method** (IDatasetsAppService.GenerateReportWithFileAsync)
```
? Validates dataset exists
? Validates dataset is Report agent
? Enqueues background job
? Returns jobId
```

**5. Returns response** (Back to Swagger UI)
```
? Status 200 OK
? Success: true
? Message: "Report generation started..."
? JobId: guid
```

---

## ? Verification Checklist

After testing in Swagger, verify:

- [ ] ? POST request works
- [ ] ? File upload successful
- [ ] ? CSV file accepted
- [ ] ? Response shows jobId
- [ ] ? Status is 200 OK
- [ ] ? Message indicates job queued
- [ ] ? Error handling works (try missing file)
- [ ] ? Invalid JSON handled gracefully

---

## ?? When to Use Other Tools

| Tool | When to Use |
|------|------------|
| **Swagger** | ? Testing now (recommended) |
| **Postman** | Need to save test scenarios |
| **cURL** | Scripting/automation |
| **Unit Tests** | CI/CD pipeline |

---

## ?? Performance Expectations

| Operation | Expected Time |
|-----------|---------------|
| File upload | < 100ms |
| CSV parsing | < 50ms |
| Response | < 200ms total |

---

## ?? Troubleshooting

### "401 Unauthorized"
- Need to add JWT token to Authorization header
- Swagger might handle this automatically if you're logged in

### "DatasetId is required"
- Enter valid dataset GUID
- Can't use Guid.Empty

### "CSV file is required"
- Must upload a file in csvFile field
- Can't leave empty

### "Only CSV files are allowed"
- File must end in .csv
- Rename file if needed

---

## ?? Do This Now

### Immediate (2 minutes):

1. **Start your app**
   ```bash
   dotnet run
   ```

2. **Open Swagger**
   ```
   http://localhost:21021/swagger/index.html
   ```

3. **Find Reports endpoint**
   - Scroll to Reports section
   - Click POST /api/reports/generate
   - Click "Try it out"

4. **Fill in values**
   - datasetId: Your Report dataset GUID
   - csvFile: Choose `test/sample_report_data.csv`
   - contextArrayJson: `{"Year":"2024"}`

5. **Click Execute**
   - See response immediately
   - Check if success = true

---

## ?? Additional Resources

### Files I Created for You:

1. **Sample CSV**: `test/sample_report_data.csv`
   - Ready-to-use test data

2. **Postman Collection**: `postman_collection_reports_api.json`
   - Pre-configured requests (if you want to use Postman later)

3. **Testing Guides**:
   - `TESTING_GUIDE_REPORTS_CONTROLLER.md` - Comprehensive
   - `TESTING_QUICK_REFERENCE.md` - Quick reference
   - `START_HERE_TESTING.md` - Getting started

---

## ? Summary

**For Testing Your ReportsController:**

1. **Start here**: Use Swagger UI ?
2. **What to test**: Valid input, error cases, edge cases
3. **Expected result**: 200 OK with jobId
4. **Next step**: Test error scenarios
5. **Later**: Add to CI/CD pipeline

**You're ready to test! ??**

---

## ?? Questions?

If something doesn't work:
1. Check `START_HERE_TESTING.md` for common issues
2. Review controller code: `ReportsController.cs`
3. Check application logs: `src/vectorapp.Web.Host/logs/`
