# ?? Swagger Testing - Visual Step-by-Step Guide

## ?? Getting Started (3 Steps)

### Step 1??: Start Your App
```powershell
cd src/vectorapp.Web.Host
dotnet run
```

Output should show:
```
Now listening on: http://localhost:44301
```

### Step 2??: Open Swagger
Navigate to:
```
http://localhost:44301/swagger/index.html
```

### Step 3??: Find Reports Endpoint
Scroll down the endpoint list until you see:
```
Reports
  POST /api/reports/generate
  GET /api/reports/status/{jobId}
```

---

## ?? What You Need Before Testing

### 1. Report Dataset GUID
Get from database:
```sql
SELECT Id, Name 
FROM Datasets 
WHERE AgentType = 'Report' 
LIMIT 1
```

**Example**: `550e8400-e29b-41d4-a716-446655440000`

### 2. Configure Dataset (Database)
```sql
UPDATE Datasets 
SET 
    SystemPrompt = 'Generate a professional business report with tables and summaries.',
    EmailCC = 'your-email@example.com',
    EmailSubject = 'Your Generated Report'
WHERE AgentType = 'Report'
```

### 3. CSV File Ready
Location: `test/sample_report_data.csv`

Preview:
```
Name,Sales,Region
John Smith,50000,West
Jane Doe,55000,East
```

---

## ?? Testing in Swagger (Click-by-Click)

### Click 1: Expand the Endpoint
**In Swagger UI:**
```
? Click "POST /api/reports/generate"
```

The endpoint expands showing:
- Parameters
- Request body model
- Responses

### Click 2: Try It Out
```
?? Button Location: Top right of the endpoint
? Click "Try it out"
```

Now the form becomes editable.

### Click 3: Fill DatasetId
```
Form Field: "datasetId"
? Paste your Report dataset GUID
Example: 550e8400-e29b-41d4-a716-446655440000
```

### Click 4: Upload CSV File
```
Form Field: "csvFile"
? Click "Choose Files"
? Select: test/sample_report_data.csv
```

File upload preview appears.

### Click 5: (Optional) Add Context JSON
```
Form Field: "contextArrayJson"
? Paste (optional):
{
  "Year": "2024",
  "Department": "Sales",
  "ReportType": "Quarterly"
}
```

### Click 6: Execute
```
?? Blue Button: "Execute"
? Click
```

The request is sent to the server.

### Click 7: Review Response
```
Response appears below:
Status: 200 OK ?
Body:
{
  "success": true,
  "message": "Report generation started...",
  "jobId": "550e8400-..."
}
```

---

## ? Response Validation

### Good Response (200 OK)
```json
{
  "success": true,
  "message": "Report generation started. You will receive the report via email shortly.",
  "jobId": "550e8400-e29b-41d4-a716-446655440001"
}
```

? **What this means:**
- Request accepted
- Background job created
- Report generation in progress
- Email will be sent when complete

### Bad Response (400 Bad Request)
```json
{
  "success": false,
  "message": "DatasetId is required."
}
```

? **Common causes:**
- Missing datasetId
- Invalid GUID format
- Empty CSV file
- Wrong dataset type

### Error Response (500 Server Error)
```json
{
  "success": false,
  "message": "An unexpected error occurred while processing your report.",
  "error": "..."
}
```

? **Check:**
- Application logs in `src/vectorapp.Web.Host/logs/`
- AI API configuration
- Email SMTP settings

---

## ?? Testing Scenarios

### Scenario A: Basic Test (No Context)

```
Step 1: Fill Form
?? datasetId: Your Report dataset GUID
?? csvFile: test/sample_report_data.csv
?? contextArrayJson: (leave empty)

Step 2: Execute

Expected Result
?? Status: 200 OK
?? success: true
?? JobId: Generated UUID
```

### Scenario B: With Context Variables

```
Step 1: Fill Form
?? datasetId: Your Report dataset GUID
?? csvFile: test/sample_report_data.csv
?? contextArrayJson: {"Year":"2024","Month":"June"}

Step 2: Execute

Expected Result
?? Status: 200 OK
?? success: true
?? Variables merged into system prompt during AI processing
```

### Scenario C: Error Test (Invalid Dataset)

```
Step 1: Fill Form
?? datasetId: 00000000-0000-0000-0000-000000000000
?? csvFile: test/sample_report_data.csv
?? contextArrayJson: (empty)

Step 2: Execute

Expected Result
?? Status: 400 Bad Request
?? message: "Dataset not found"
```

---

## ?? Checking Report Status

After getting a jobId:

### In Swagger

```
Step 1: Find "GET /api/reports/status/{jobId}"

Step 2: Click "Try it out"

Step 3: Paste jobId in field
Example: 550e8400-e29b-41d4-a716-446655440001

Step 4: Click "Execute"

Step 5: See response:
{
  "jobId": "550e8400-...",
  "status": "queued",
  "progress": 0
}
```

---

## ?? Verifying Report Was Generated

### Check 1: Email Inbox ??
Look for email sent to address in `Dataset.EmailCC`
- ? Subject: From `Dataset.EmailSubject`
- ? Attachment: PDF report file

### Check 2: Application Logs ??
Location: `src/vectorapp.Web.Host/logs/`

Look for:
```
INFO: Report Agent ExecuteReportAsync for dataset '...'
INFO: Step 1: Parsing CSV data...
INFO: Parsed 3 records from CSV
INFO: Step 2: Merging context into system prompt...
INFO: Step 3: Calling AI to generate HTML report...
INFO: HTML report generated successfully
INFO: Step 5: Converting HTML to PDF...
INFO: Step 6: Emailing report...
INFO: Report generation completed successfully
```

### Check 3: Job Status ??
Use GET `/api/reports/status/{jobId}` endpoint to track progress

---

## ?? Troubleshooting in Swagger

### Problem: Endpoint Not Visible

```
? "I don't see Reports section in Swagger"

? Fix:
1. Refresh Swagger page (F5)
2. Restart app: dotnet run
3. Check app started on :44301
4. Reload Swagger: http://localhost:44301/swagger/index.html
```

### Problem: 401 Unauthorized

```
? Response: 401 Unauthorized

? Fix:
1. Close Swagger
2. Log in to the app first
3. Return to Swagger
4. Session should be auto-used
```

### Problem: 400 Bad Request - CSV File Required

```
? Response: "CSV file is required"

? Fix:
1. Click "Choose Files" for csvFile
2. Select test/sample_report_data.csv
3. File should preview in form
4. Try again
```

### Problem: 400 Bad Request - Dataset Not Found

```
? Response: "Dataset not found"

? Fix:
1. Verify GUID is correct:
   SELECT Id FROM Datasets WHERE AgentType = 'Report'
2. Check you copied entire GUID
3. Ensure it's a valid Report dataset (AgentType = 'Report')
```

### Problem: 500 Server Error

```
? Response: 500 Internal Server Error

? Fix:
1. Check logs: src/vectorapp.Web.Host/logs/
2. Verify AI API keys in appsettings.json
3. Check email SMTP settings
4. Ensure dataset has SystemPrompt configured
5. Check EmailCC is not empty
```

---

## ?? Quick Reference Table

| What | Where | How |
|-----|-------|-----|
| **Start App** | PowerShell | `cd src/vectorapp.Web.Host && dotnet run` |
| **Open Swagger** | Browser | `http://localhost:44301/swagger/index.html` |
| **Find Endpoint** | Swagger | Scroll to "Reports" section |
| **Enable Edit** | Swagger | Click "Try it out" button |
| **Fill DatasetId** | Form | Paste Report dataset GUID |
| **Upload CSV** | Form | Click "Choose Files" ? Select CSV |
| **Add Context** | Form | Paste JSON (optional) |
| **Send Request** | Form | Click blue "Execute" button |
| **View Response** | Swagger | See status and JSON response |
| **Check Email** | Email Client | Look for Report in inbox |
| **Check Logs** | File System | Open `src/vectorapp.Web.Host/logs/` |

---

## ? Tips for Success

### Before You Test:
- [ ] App is running (check port 44301)
- [ ] Swagger loads without errors
- [ ] You found the Reports section
- [ ] You have dataset GUID
- [ ] Dataset has all required fields configured
- [ ] CSV file exists and is valid

### During Test:
- Start with minimal inputs (no context)
- Check response carefully
- Note the JobId
- Don't assume immediate email

### After Test:
- Check email (may take 10-30 seconds)
- Check logs if error
- Try with context variables
- Experiment with different CSVs

---

## ?? Learning Path

1. **First Test**: Use basic scenario (no context)
2. **Second Test**: Add context variables
3. **Third Test**: Try error scenarios
4. **Fourth Test**: Use your own CSV data
5. **Production Use**: Integrate with frontend

---

**Ready? Start your app and open Swagger!** ??

See `SWAGGER_TESTING_COMPLETE_GUIDE.md` for detailed information.
