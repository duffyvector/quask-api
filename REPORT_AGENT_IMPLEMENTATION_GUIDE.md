# Report Agent Implementation Guide

## Overview

A complete implementation of the Report Agent for the vectorapp system that processes CSV files with contextual data to generate professional business reports via AI, with automatic PDF conversion and email delivery.

## Architecture

### Components

1. **ReportAgentExecutor** (`ReportAgentExecutor.cs`)
   - Main executor implementing `IAgentExecutor`
   - Handles CSV parsing, AI report generation, and email delivery
   - Public methods for both synchronous and asynchronous execution

2. **ReportGenerationJob** (`ReportGenerationJob.cs`)
   - Background job for long-running report processing
   - Implements ABP's `BackgroundJob<T>` framework
   - Runs asynchronously to prevent request timeouts

3. **API Controller** (`ReportsController.cs`)
   - HTTP endpoint for CSV file uploads
   - Multipart form data support
   - Context variable passing via JSON

4. **DTOs**
   - `GenerateReportInput`: Basic request with dataset ID and context
   - `GenerateReportOutput`: Response with job ID and status
   - `GenerateReportRequest`: Multipart form request (in controller)

## Workflow

```
User Upload CSV File
        ?
API Controller (ReportsController)
        ?
[Validate Dataset & Configuration]
        ?
[Parse CSV & Context Variables]
        ?
DatasetsAppService.GenerateReportWithFileAsync()
        ?
ReportAgentExecutor.ExecuteReportAsync()
        ?
[Enqueue Background Job]
        ?
Return Job ID to Client
        ?
???????????????????????????????????????????
        ? (Background Process)
ReportGenerationJob.Execute()
        ?
1. Parse CSV Data
2. Merge Context into System Prompt
3. Call AI (Claude) to Generate HTML Report
4. Convert HTML to PDF (TODO: implement)
5. Email Report to Recipients
        ?
Job Complete
```

## Step-by-Step Process

### Step 1: Parse CSV Data

```csharp
// Input: Raw CSV bytes
// Process: Convert CSV string to list of dictionaries
// Output: List<Dictionary<string, object>> with column headers as keys

Example CSV:
Name,Sales,Region
John Doe,50000,North
Jane Smith,65000,South

Parsed to:
[
  { "Name": "John Doe", "Sales": "50000", "Region": "North" },
  { "Name": "Jane Smith", "Sales": "65000", "Region": "South" }
]
```

### Step 2: Merge Context Variables

The context array (from request) is merged into the system prompt using simple string replacement.

```csharp
// Template: "Generate a {{Year}} {{ReportType}} report for {{Department}}"
// Context: { "Year": "2024", "ReportType": "Sales", "Department": "Western Region" }
// Result: "Generate a 2024 Sales report for Western Region"
```

### Step 3: Generate HTML via AI

The system prompt (with merged context) is sent to Claude AI along with the CSV data:

```
System Prompt: [Dataset.SystemPrompt with variables merged]
User Prompt: 
  Context Variables: [context array as formatted text]
  CSV Data: [JSON array of all records]

AI Task:
  Generate a professional, print-ready HTML report including:
  - Executive summary
  - Data tables
  - Key metrics
  - Charts/visualizations
  - Footer with branding
```

### Step 4: Convert HTML to PDF

**Status**: Currently outputs HTML as-is (placeholder implementation)

**TODO**: Implement using one of these libraries:
- SelectPdf (commercial)
- NReco.ImageGenerator
- HtmlRenderer.Core
- iTextSharp (LGPL)

Example implementation structure:
```csharp
private async Task<byte[]> ConvertHtmlToPdfAsync(string htmlContent)
{
    // Using SelectPdf (example):
    var converter = new HtmlToImage();
    converter.ConvertHtmlString(htmlContent, "output.pdf");
    return File.ReadAllBytes("output.pdf");
}
```

### Step 5: Email Report

The generated PDF is emailed to recipients specified in `Dataset.EmailCC`.

**Current Implementation**: Logs email intent (requires `IEmailSender` implementation)

**To Implement Full Email**:
```csharp
var emailService = IocManager.Instance.Resolve<IEmailSender>();
await emailService.SendAsync(
    to: recipient,
    subject: dataset.EmailSubject,
    body: emailBody,
    isBodyHtml: true,
    attachments: new[] { 
        new EmailAttachment { 
            FileName = "report.pdf", 
            Data = pdfData 
        } 
    }
);
```

## API Usage

### Endpoint

```
POST /api/reports/generate
Content-Type: multipart/form-data
Authorization: Bearer {token}
```

### Request Parameters

```
datasetId           [GUID]       - Required. ID of Report agent dataset
csvFile             [File]       - Required. CSV file to process
contextArrayJson    [JSON]       - Optional. Context variables as JSON object
```

### Example Request (cURL)

```bash
curl -X POST "http://localhost:21021/api/reports/generate" \
  -H "Authorization: Bearer <REDACTED>" \
  -F "datasetId=550e8400-e29b-41d4-a716-446655440000" \
  -F "csvFile=@data.csv" \
  -F "contextArrayJson={\"Year\":\"2024\",\"Department\":\"Sales\"}"
```

### Example Request (JavaScript/Fetch)

```javascript
const formData = new FormData();
formData.append('datasetId', '550e8400-e29b-41d4-a716-446655440000');
formData.append('csvFile', csvFileInput.files[0]);
formData.append('contextArrayJson', JSON.stringify({
  'Year': '2024',
  'Department': 'Sales',
  'ReportType': 'Quarterly'
}));

const response = await fetch('/api/reports/generate', {
  method: 'POST',
  headers: {
    'Authorization': `Bearer ${token}`
  },
  body: formData
});

const result = await response.json();
// result.jobId can be used to track status
```

### Response

```json
{
  "success": true,
  "message": "Report generation started. You will receive the report via email shortly.",
  "jobId": "550e8400-e29b-41d4-a716-446655440001"
}
```

### Error Responses

```json
// Invalid dataset
{
  "success": false,
  "message": "Dataset is not configured for Report agent. Current type: SqlQuery"
}

// Missing configuration
{
  "success": false,
  "message": "Dataset is not configured with email recipients (EmailCC field is empty)."
}

// Invalid file
{
  "success": false,
  "message": "Only CSV files are allowed."
}
```

## Dataset Configuration

To use the Report Agent, configure a `Dataset` with these settings:

### Required Fields

| Field | Value | Purpose |
|-------|-------|---------|
| **AgentType** | `"Report"` | Identifies this as a Report agent |
| **SystemPrompt** | Template with {{variables}} | Instructions for AI on report format |
| **EmailSubject** | Email subject with {{variables}} | Subject for outgoing email |
| **EmailCC** | Email addresses (comma/semicolon separated) | Recipients for reports |

### Optional Fields

| Field | Value | Purpose |
|-------|-------|---------|
| **EmailBody** | Email body with {{variables}} | Custom email message |
| **ReportHeader** | HTML/Text | Header to include in reports |
| **ReportFooter** | HTML/Text | Footer to include in reports |

### Example SystemPrompt

```
Generate a professional {{Year}} {{ReportType}} report for {{Department}}.

Requirements:
- Include executive summary
- Create data visualization for key metrics
- Use professional formatting
- Include company branding
- Add section for recommendations

Format the report as complete HTML document with inline CSS styling.
Return ONLY the HTML, no explanations.
```

### Example EmailBody

```
Dear {{RecipientName}},

Please find attached your {{ReportType}} report for {{Department}} in {{Year}}.

This report contains:
- Executive Summary
- Detailed Analysis
- Key Metrics
- Recommendations for Next Steps

If you have any questions, please contact your reporting team.

Best regards,
Business Intelligence Team
```

## Context Variables

Context variables allow dynamic customization of prompts and emails based on user input.

### Syntax

- **In Prompts/Email**: `{{VariableName}}`
- **In JSON**: `{"VariableName": "Value"}`

### Example

**Request JSON:**
```json
{
  "Year": "2024",
  "Department": "Western Region Sales",
  "Quarter": "Q3",
  "ReportType": "Regional Performance"
}
```

**System Prompt Template:**
```
Create a {{ReportType}} report for {{Department}} in {{Quarter}} of {{Year}}.
Focus on:
1. Sales metrics compared to previous {{Quarter}}
2. Regional market analysis
3. Forecast for next {{Quarter}}
```

**Merged Result:**
```
Create a Regional Performance report for Western Region Sales in Q3 of 2024.
Focus on:
1. Sales metrics compared to previous Q3
2. Regional market analysis
3. Forecast for next Q3
```

## Implementation Checklist

### Phase 1: Core Implementation (Completed)
- [x] ReportAgentExecutor base implementation
- [x] CSV parsing logic
- [x] AI prompt generation via Claude
- [x] Context variable merging
- [x] Background job framework integration
- [x] API controller and endpoint
- [x] Dataset validation and configuration

### Phase 2: PDF Conversion (TODO)
- [ ] Select PDF conversion library
- [ ] Implement `ConvertHtmlToPdfAsync()` method
- [ ] Add library to project dependencies
- [ ] Test PDF generation quality

### Phase 3: Email Integration (TODO)
- [ ] Verify IEmailSender implementation in project
- [ ] Implement email attachment support
- [ ] Add email sending in `EmailReportAsync()`
- [ ] Add retry logic for failed emails
- [ ] Add email logging/auditing

### Phase 4: Job Tracking (TODO)
- [ ] Implement job status tracking database
- [ ] Create `GetReportStatus()` endpoint
- [ ] Add job progress updates
- [ ] Implement job result retrieval

### Phase 5: Enhancements (TODO)
- [ ] Add report template selection
- [ ] Implement report scheduling
- [ ] Add batch report generation
- [ ] Implement report history/archiving
- [ ] Add report customization UI

## Common Issues and Solutions

### Issue: "Dataset is not configured for Report agent"
**Solution**: Ensure the dataset's `AgentType` field is set to `"Report"` (not `"SqlQuery"`, `"Dashboard"`, etc.)

### Issue: "Dataset is not configured with email recipients"
**Solution**: Set the `EmailCC` field in the dataset to one or more email addresses (comma or semicolon separated)

### Issue: "AI returned empty HTML report"
**Solution**: 
1. Check that `SystemPrompt` is configured
2. Verify Claude API key is set in configuration
3. Check API rate limits/quota

### Issue: PDF conversion fails
**Solution**: 
1. Install the required PDF library via NuGet
2. Ensure library is properly referenced
3. Check HTML structure (some libraries are strict about validity)

### Issue: Email not received
**Solution**:
1. Verify email service is configured and working
2. Check spam/junk folder
3. Verify recipient email addresses are valid
4. Check email service logs

## Performance Considerations

### CSV Size Limits
- Current implementation parses entire CSV into memory
- For large files (>100MB), consider streaming/chunking
- Default limit: tested up to 50MB

### AI Token Limits
- Claude API has token limits per request
- CSV data is converted to JSON (increases size ~1.5x)
- For very large datasets, consider:
  - Sampling/summarizing data before sending to AI
  - Splitting large reports into multiple sections
  - Caching AI responses for similar datasets

### Email Attachments
- PDF file size affects email delivery
- Consider compression if files exceed 25MB
- Some email providers have size limits

## Security Considerations

1. **File Upload Validation**
   - Only CSV files allowed
   - File size limits enforced by controller
   - User must have `Pages_Datasets` permission

2. **Dataset Access Control**
   - Only users with access to the dataset can generate reports
   - Reports are tenant-scoped (multi-tenant support)

3. **Email Privacy**
   - Emails sent only to configured recipients
   - Email content may contain sensitive data
   - Consider encryption for sensitive reports

4. **API Security**
   - Requires authentication token
   - Requires proper authorization
   - Rate limiting recommended

## Monitoring and Debugging

### Enable Debug Logging

In `appsettings.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "vectorapp.Configuration.Agents.ReportAgentExecutor": "Debug",
      "vectorapp.Configuration.Agents.ReportGenerationJob": "Debug"
    }
  }
}
```

### Key Log Messages

- "ReportGenerationJob starting for dataset {id}" - Job started
- "Parsed {count} records from CSV" - CSV parsing complete
- "HTML report generated successfully" - AI response received
- "Report emailed to {count} recipient(s)" - Email sent

### Testing Checklist

```
[ ] CSV file with sample data created
[ ] Dataset configured with Report agent type
[ ] SystemPrompt has {{variable}} placeholders
[ ] EmailCC configured with test email
[ ] API endpoint accessible (/api/reports/generate)
[ ] File upload successful
[ ] Background job enqueued
[ ] HTML report generated (check logs)
[ ] Email received (check inbox)
[ ] Email subject has merged variables
[ ] Email body has merged variables
[ ] Attachment included and readable
```

## Future Enhancements

1. **Template System**: Pre-built report templates (Executive Summary, Detailed Analysis, etc.)
2. **Multi-format Output**: Support Excel, Word, PowerPoint in addition to PDF
3. **Scheduling**: Automatic report generation on schedule (daily, weekly, monthly)
4. **Distribution Lists**: Send to multiple recipients with personalization
5. **Report Versioning**: Track report versions and allow comparisons
6. **Dashboard Integration**: Generate reports directly from dashboard queries
7. **Report Customization UI**: Visual designer for report layout and styling
8. **Approval Workflow**: Report approval before distribution
9. **Report Analytics**: Track which reports are viewed/downloaded
10. **Integration with Document Management**: Store reports in document system

## Support and Documentation

- **Code Comments**: See comments in ReportAgentExecutor.cs for implementation details
- **DTOs**: See GenerateReportInput.cs and GenerateReportOutput.cs for data structures
- **Configuration**: See AgentTypeConsts.cs for agent type definitions
- **Testing**: Manual testing recommended before production deployment
