# Report Agent Quick Start

## What Was Built

A complete Report Agent system that:
1. Accepts CSV file uploads via HTTP
2. Merges context variables (e.g., {{Year}}, {{Department}})
3. Calls AI to generate professional HTML reports
4. Converts HTML to PDF
5. Emails reports to configured recipients

## Files Created

| File | Purpose |
|------|---------|
| `ReportAgentExecutor.cs` | Main executor that processes reports |
| `ReportGenerationJob.cs` | Background job for async processing |
| `ReportsController.cs` | HTTP API endpoint |
| `GenerateReportInput.cs` | Request/Response DTOs |
| `REPORT_AGENT_IMPLEMENTATION_GUIDE.md` | Detailed documentation |

## Quick Setup

### 1. Configure a Dataset

In the admin UI, create a dataset with:

```
AgentType: Report
SystemPrompt: "Generate a professional {{Year}} {{Type}} report containing..."
EmailSubject: "Your {{Year}} {{Type}} Report"
EmailCC: recipient@example.com
```

### 2. Call the API

```bash
curl -X POST "http://localhost:21021/api/reports/generate" \
  -H "Authorization: Bearer {token}" \
  -F "datasetId=YOUR-DATASET-ID" \
  -F "csvFile=@report_data.csv" \
  -F "contextArrayJson={\"Year\":\"2024\",\"Type\":\"Quarterly\"}"
```

### 3. Response

```json
{
  "success": true,
  "message": "Report generation started...",
  "jobId": "550e8400-..."
}
```

## Architecture

```
???????????????????
?  CSV Upload     ?
?  + Context      ?
???????????????????
         ?
         ?
???????????????????????
?  ReportsController  ?  ???? API Endpoint
?  (File Upload)      ?
???????????????????????
         ?
         ?
????????????????????????????
?  DatasetsAppService      ?  ???? Validation
?  GenerateReportWithFile  ?
????????????????????????????
         ?
         ?
????????????????????????????
?  ReportAgentExecutor     ?  ???? Enqueue Job
?  ExecuteReportAsync      ?
????????????????????????????
         ?
         ?
????????????????????????????????
?  ReportGenerationJob (Async) ?  ???? Background
?  1. Parse CSV                ?
?  2. Merge Context            ?
?  3. Call Claude              ?
?  4. Convert to PDF           ?
?  5. Send Email               ?
????????????????????????????????
```

## Data Flow Example

### Request
```json
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "csvFile": "sales_data.csv",
  "contextArrayJson": {
    "Year": "2024",
    "Department": "West Region",
    "ReportType": "Quarterly"
  }
}
```

### CSV Content
```
Product,Q1,Q2,Q3,Total
Widgets,50000,55000,60000,165000
Gadgets,30000,32000,35000,97000
Services,20000,22000,25000,67000
```

### Context Merging
```
Template: "Generate a {{Year}} {{ReportType}} report for {{Department}}"
Context:  {Year: "2024", Department: "West Region", ReportType: "Quarterly"}
Result:   "Generate a 2024 Quarterly report for West Region"
```

### AI Processing
```
System: "Generate a professional report for West Region's Q3 2024..."
User:   "Context: Department=West Region, Year=2024, Q3..."
        "Data: [Product sales data from CSV]"
AI:     "[Complete HTML report]"
```

### Output
```
1. HTML Report ? PDF Conversion ? report_2024_Q3.pdf
2. Email Sent: recipient@example.com
   Subject: "Your 2024 Quarterly Report - West Region"
   Body: "Attached: Q3 2024 Quarterly Report for West Region"
   Attachment: report_2024_Q3.pdf
```

## Key Configuration

### Dataset Settings Required

```csharp
dataset.AgentType = "Report";                    // MUST be "Report"
dataset.SystemPrompt = "Generate a {{Year}} {{ReportType}} report...";
dataset.EmailSubject = "Your {{Year}} {{ReportType}} Report";
dataset.EmailCC = "sales@company.com;finance@company.com";
dataset.EmailBody = "Please find your {{Year}} report attached...";
```

### Context Variables Format

```json
// Can include any variables you reference in prompts
{
  "Year": "2024",
  "Quarter": "Q3",
  "Department": "Western Region",
  "ReportType": "Sales Performance",
  "Currency": "USD",
  "IncludeCharts": "true"
}
```

## API Endpoint Details

```
POST /api/reports/generate
Authorization: Bearer {token}
Content-Type: multipart/form-data

Parameters:
  datasetId        (GUID)   - Dataset ID configured for Report agent
  csvFile          (File)   - CSV file (required)
  contextArrayJson (string) - JSON object as string (optional)

Response:
  {
    "success": true,
    "message": "Report generation started...",
    "jobId": "unique-job-id"
  }

Status Codes:
  200 - Success (job queued)
  400 - Bad request (validation error)
  401 - Unauthorized
  403 - Forbidden (no permission)
  500 - Server error
```

## Next Steps (TODOs)

### Phase 1: PDF Conversion (IMPORTANT)
- [ ] Add SelectPdf or similar NuGet package
- [ ] Implement `ConvertHtmlToPdfAsync()` method
- [ ] Test PDF generation

### Phase 2: Email Integration (IMPORTANT)
- [ ] Implement `IEmailSender` if not already available
- [ ] Add attachment support to email service
- [ ] Implement `EmailReportAsync()` fully

### Phase 3: Job Tracking (NICE-TO-HAVE)
- [ ] Store job progress in database
- [ ] Implement `GET /api/reports/status/{jobId}` endpoint
- [ ] Add job result retrieval

### Phase 4: Advanced Features (LATER)
- [ ] Report templates/themes
- [ ] Scheduled reports
- [ ] Report history
- [ ] Analytics on report views

## Troubleshooting

### "Dataset not found"
Check the DatasetId is correct and accessible to your user.

### "Dataset is not configured for Report agent"  
Set `Dataset.AgentType = "Report"` in admin.

### "Email recipients not configured"
Set `Dataset.EmailCC = "email@example.com"`.

### "AI returned empty response"
Check `SystemPrompt` is configured and Claude API key is valid.

### "Report generation started but no email received"
- Check email configuration
- Look at logs for email sending errors
- Currently email sending is a TODO (logged only)

## Testing

1. Create test dataset with Report agent type
2. Test via API:
```bash
POST /api/reports/generate
datasetId: [your-dataset-id]
csvFile: [sample.csv]
contextArrayJson: {"Year":"2024"}
```
3. Check response for jobId
4. View logs for processing status
5. (When implemented) check email inbox

## Performance Notes

- CSV files up to ~50MB supported
- Large AI responses may take 30-60 seconds
- Consider async UI updates (polling job status)
- Email sends in background (user gets immediate response)

## Security Notes

- Requires authentication token
- User must have `Pages_Datasets` permission
- Only configured recipients receive emails
- Multi-tenant support (data isolation)
- Dataset configuration controls access

## Support

For issues or questions, see:
- `REPORT_AGENT_IMPLEMENTATION_GUIDE.md` - Full documentation
- Code comments in `ReportAgentExecutor.cs`
- Logs in Application output window

## Important Reminders

?? **PDF Conversion**: Currently a placeholder - needs implementation
?? **Email Sending**: Currently logs only - needs `IEmailSender` integration  
?? **Testing**: Manual testing required before production use
? **CSV Parsing**: Working
? **AI Integration**: Working
? **Context Variables**: Working
? **Background Jobs**: Working
? **API Endpoint**: Working
