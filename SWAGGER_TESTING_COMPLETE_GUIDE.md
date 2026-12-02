# ?? Testing ReportsController in Swagger - Complete Guide

## Quick Start (3 Steps)

### Step 1: Start Your Application
```powershell
cd src/vectorapp.Web.Host
dotnet run
```

Wait for the app to start. You should see:
```
Listening on http://localhost:44301
```

### Step 2: Open Swagger UI
```
http://localhost:44301/swagger/index.html
```

### Step 3: Find and Test the Endpoint
Scroll down to find the **"Reports"** section and the **"POST /api/reports/generate"** endpoint.

---

## Detailed Testing Steps

### Finding the Endpoint in Swagger

1. **Open Swagger**: `http://localhost:44301/swagger/index.html`
2. **Look for "Reports" section** - should show:
   ```
   Reports
   ??? GET /api/reports/status/{jobId}
   ??? POST /api/reports/generate
   ```
3. **Click on "POST /api/reports/generate"** to expand it

### Preparing Test Data

Before testing, you need:

#### 1. Get Your Report Dataset GUID
In your database, find a dataset with `AgentType = 'Report'`:

```sql
SELECT Id, Name, AgentType, EmailCC, EmailSubject 
FROM Datasets 
WHERE AgentType = 'Report'
LIMIT 1
```

**Save this GUID** - you'll need it for the test.

#### 2. Verify Dataset Configuration
Make sure your Report dataset has:
- ? **AgentType**: "Report"
- ? **SystemPrompt**: Some AI instructions (e.g., "Generate a professional business report...")
- ? **EmailCC**: Email addresses (e.g., "test@example.com")
- ? **EmailSubject**: Email subject (e.g., "Your Report")
- ? **EmailBody**: (Optional) Custom email body

**Example SQL Update:**
```sql
UPDATE Datasets 
SET 
    SystemPrompt = 'You are a professional report generator. Generate clear, well-formatted HTML reports with proper headers, sections, and data tables. Use professional styling.',
    EmailCC = 'your-email@example.com',
    EmailSubject = 'Generated Report',
    EmailBody = 'Please see the attached report.'
WHERE AgentType = 'Report' AND Id = '<your-guid>'
```

#### 3. Use Sample CSV File
A sample CSV is included: `test/sample_report_data.csv`

Contents:
```csv
Name,Sales,Region,Q1_Target,Q1_Actual,Q2_Target,Q2_Actual
John Smith,50000,West,45000,50000,48000,52000
Jane Doe,55000,East,52000,55000,54000,58000
Bob Johnson,48000,North,46000,48000,47000,51000
```

---

## Testing in Swagger - Step by Step

### Step 1: Click "Try it out"
In Swagger, click the **"Try it out"** button for POST /api/reports/generate

### Step 2: Fill in the Parameters

#### DatasetId (Form Field)
- **Name**: datasetId
- **Type**: Paste your Report dataset GUID
- **Example**: `550e8400-e29b-41d4-a716-446655440000`

#### CsvFile (File Upload)
- **Name**: csvFile
- **Type**: Click "Choose Files"
- **Select**: `test/sample_report_data.csv` from your project

#### ContextArrayJson (Optional)
- **Name**: contextArrayJson
- **Type**: JSON string
- **Example**:
```json
{
  "ProjectName": "Sales Report",
  "Year": "2024",
  "Department": "Sales",
  "ReportType": "Quarterly"
}
```

### Step 3: Execute
Click the blue **"Execute"** button

### Expected Response

**Status Code**: 200 OK

**Response Body**:
```json
{
  "success": true,
  "message": "Report generation started. You will receive the report via email shortly.",
  "jobId": "550e8400-e29b-41d4-a716-446655440001"
}
```

---

## Validating the Test

### Success Indicators ?

1. **Response Code**: 200 OK
2. **Success Field**: `true`
3. **Message**: Contains "Report generation started"
4. **JobId**: Non-empty GUID

### Error Responses ?

| Status | Error Message | Fix |
|--------|---------------|-----|
| 400 | "CSV file is required" | Upload a CSV file |
| 400 | "DatasetId is required" | Enter valid dataset GUID |
| 400 | "Only CSV files are allowed" | Ensure file is .csv |
| 400 | "Dataset is not configured for Report agent" | Wrong dataset type |
| 400 | "EmailCC is empty" | Configure email recipients in dataset |
| 401 | Unauthorized | Add JWT token to Authorization header |
| 500 | Server error | Check app logs |

---

## Testing Different Scenarios

### Scenario 1: Minimal Request
```
datasetId: Your Report dataset GUID
csvFile: test/sample_report_data.csv
contextArrayJson: (leave empty)
```

**Expected**: 200 OK - Report generated with default context

### Scenario 2: With Context Variables
```
datasetId: Your Report dataset GUID
csvFile: test/sample_report_data.csv
contextArrayJson: {"Year":"2024","Department":"Sales"}
```

**Expected**: 200 OK - Report generated with context merged into system prompt

### Scenario 3: Test with Different CSV
Create your own CSV file with different data:
```csv
Product,Q1,Q2,Q3,Q4
Product A,1000,1200,1400,1600
Product B,2000,2100,2200,2300
Product C,3000,2900,2800,2700
```

Upload it instead of sample file.

**Expected**: 200 OK - Report generated from your data

### Scenario 4: Error Test - Invalid Dataset
```
datasetId: 00000000-0000-0000-0000-000000000000
csvFile: test/sample_report_data.csv
contextArrayJson: (empty)
```

**Expected**: 400 Bad Request - "Dataset not found"

---

## Status Check Endpoint

After getting a JobId from the generate endpoint, you can check status:

### In Swagger:
1. **Find**: GET /api/reports/status/{jobId}
2. **Click**: "Try it out"
3. **jobId**: Paste the JobId from generate response
4. **Execute**

### Expected Response:
```json
{
  "jobId": "550e8400-e29b-41d4-a716-446655440001",
  "status": "queued",
  "message": "Report is being generated",
  "progress": 0
}
```

**Note**: Current implementation shows placeholder status. For production, implement job tracking database.

---

## Troubleshooting

### "Endpoint Not Found" (404)
- ? Restart app: `dotnet run`
- ? Check Swagger shows the Reports section
- ? Rebuild: `dotnet clean && dotnet build`

### "Unauthorized" (401)
- ? Check you're logged in to the app
- ? Swagger should auto-use your session
- ? If still failing, add Bearer token manually

### "Bad Request" (400)
- ? Check CSV file is valid
- ? Verify DatasetId is actual GUID format
- ? Ensure dataset has AgentType = 'Report'
- ? Check email configuration in dataset

### "Server Error" (500)
- ? Check application logs: `src/vectorapp.Web.Host/logs/`
- ? Verify AI API keys are configured
- ? Check email SMTP settings

### Upload Not Working
- ? Refresh Swagger page
- ? Make sure file is under 100MB
- ? Check file is valid CSV format

---

## What Happens After You Execute

When you click Execute, the following happens:

1. ? **Controller validates** your inputs
2. ? **Reads CSV file** into memory
3. ? **Parses context JSON** (if provided)
4. ? **Calls service layer** to start background job
5. ? **Returns JobId** for tracking
6. ? **Background job queued** to:
   - Parse CSV data
   - Generate HTML report using AI
   - Convert HTML to PDF
   - Send email with PDF
   - Update job status

The HTTP response is immediate, but the actual report generation happens in the background.

---

## Checking If Report Was Generated

After executing, the report generation happens in the background:

### 1. Check Application Logs
```
src/vectorapp.Web.Host/logs/
```

Look for entries like:
```
INFO: Report Agent ExecuteReportAsync for dataset '...'
INFO: Step 1: Parsing CSV data...
INFO: Step 2: Merging context into system prompt...
INFO: HTML report generated successfully
INFO: PDF generated successfully
INFO: Report emailed successfully to ...
```

### 2. Check Email
The email should arrive at the address(es) configured in `Dataset.EmailCC`

### 3. Check Job Status
```
GET /api/reports/status/{jobId}
```

---

## Tips for Successful Testing

### ? DO:
- Start with minimal inputs (no context)
- Use the provided sample CSV first
- Verify dataset configuration before testing
- Check logs if something fails
- Use same JWT token (Swagger auto-handles)

### ? DON'T:
- Upload non-CSV files
- Leave required fields empty
- Use invalid GUIDs
- Test without proper dataset setup
- Mix up Report dataset with other types

---

## Complete Test Checklist

Before executing in Swagger:

- [ ] App is running on `http://localhost:44301`
- [ ] Swagger loads at `/swagger/index.html`
- [ ] You found the Reports section
- [ ] You have a Report dataset GUID
- [ ] Dataset has SystemPrompt configured
- [ ] Dataset has EmailCC configured
- [ ] Dataset has EmailSubject configured
- [ ] CSV file exists: `test/sample_report_data.csv`
- [ ] CSV file is not corrupted
- [ ] You're logged in to the app
- [ ] You have valid JWT token (Swagger auto-handles)

---

## Next Steps

1. **After successful 200 response**: Check your email for the generated report
2. **If email doesn't arrive**: Check application logs and SMTP configuration
3. **To use with real data**: Replace sample CSV with your data
4. **For automation**: Use Postman collection provided in `postman_collection_reports_api.json`

---

## Quick Reference

| Item | Value |
|------|-------|
| **Swagger URL** | `http://localhost:44301/swagger/index.html` |
| **Endpoint** | `POST /api/reports/generate` |
| **Method** | POST |
| **Content-Type** | multipart/form-data |
| **Auth** | JWT Bearer (auto in Swagger) |
| **Sample Data** | `test/sample_report_data.csv` |
| **Postman Collection** | `postman_collection_reports_api.json` |

---

**Ready to test?** Start the app and open Swagger! ??
