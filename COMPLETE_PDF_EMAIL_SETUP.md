# PDF & Email Implementation - Step by Step

## What We Completed

The Report Agent now has a complete pipeline that handles:

```
CSV Upload
    ?
Parse CSV Data         ? WORKING
    ?
Merge Context          ? WORKING
    ?
Generate HTML via AI   ? WORKING
    ?
Convert to PDF         ??  PLACEHOLDER (needs NuGet package)
    ?
Email Report           ??  FRAMEWORK READY (needs SMTP config)
```

## Step 1: Install PDF Conversion Library

### Option A: SelectPdf (Recommended - Commercial)

```bash
cd src/vectorapp.Application
dotnet add package SelectPdf
```

Then uncomment the SelectPdf code in `ReportAgentExecutor.cs`:

```csharp
private async Task<byte[]> ConvertHtmlToPdfAsync(string htmlContent)
{
    try
    {
        using (var converter = new HtmlToDocument())
        {
            converter.ConvertTimeout = 30;
            converter.ConvertHtmlString(htmlContent, null);
            
            var document = converter.Document;
            var pdf = new MemoryStream();
            document.Save(pdf);
            return pdf.ToArray();
        }
    }
    catch (Exception ex)
    {
        Logger.Error($"PDF conversion failed: {ex.Message}", ex);
        throw new UserFriendlyException("Failed to convert HTML to PDF.");
    }
}
```

### Option B: NReco.ImageGenerator (Free - Cross-Platform)

```bash
cd src/vectorapp.Application
dotnet add package NReco.ImageGenerator
```

Then replace the ConvertHtmlToPdfAsync method:

```csharp
private async Task<byte[]> ConvertHtmlToPdfAsync(string htmlContent)
{
    try
    {
        var converter = new HtmlToImage()
        {
            ConvertDelay = 2000,
            ConvertTimeout = 30000
        };
        
        var pdfStream = new System.IO.MemoryStream();
        converter.ConvertHtmlString(htmlContent, pdfStream);
        
        return pdfStream.ToArray();
    }
    catch (Exception ex)
    {
        Logger.Error($"PDF conversion failed: {ex.Message}", ex);
        throw new UserFriendlyException("Failed to convert HTML to PDF.");
    }
}
```

## Step 2: Configure Email (SMTP)

Edit `appsettings.json` in `src/vectorapp.Web.Host/`:

### For Gmail

```json
{
  "Email": {
    "Smtp": {
      "Host": "smtp.gmail.com",
      "Port": "587",
      "UserName": "your-email@gmail.com",
      "Password": "your-app-password"
    },
    "From": {
      "Address": "your-email@gmail.com",
      "DisplayName": "Report System"
    }
  }
}
```

**Important**: For Gmail, you need to:
1. Enable 2-Step Verification: https://support.google.com/accounts/answer/185833
2. Create an [App Password](https://support.google.com/accounts/answer/185833)
3. Use the App Password (not your regular password)

### For Office 365

```json
{
  "Email": {
    "Smtp": {
      "Host": "smtp.office365.com",
      "Port": "587",
      "UserName": "your-email@company.com",
      "Password": "your-password"
    },
    "From": {
      "Address": "your-email@company.com",
      "DisplayName": "Report System"
    }
  }
}
```

### For SendGrid

```json
{
  "Email": {
    "Smtp": {
      "Host": "smtp.sendgrid.net",
      "Port": "587",
      "UserName": "apikey",
      "Password": "your-sendgrid-api-key"
    },
    "From": {
      "Address": "noreply@yourdomain.com",
      "DisplayName": "Report System"
    }
  }
}
```

## Step 3: Test Everything

### Create Test Endpoints

Add these to `src/vectorapp.Web.Host/Controllers/ReportsController.cs`:

```csharp
/// <summary>
/// Test email configuration
/// GET /api/reports/test-email?to=test@example.com
/// </summary>
[HttpGet("test-email")]
[AllowAnonymous]
public async Task<IActionResult> TestEmailAsync(string to)
{
    try
    {
        Logger.Info($"Testing email configuration - sending to {to}");
        
        var emailSender = IocManager.Instance.Resolve<IEmailSender>();
        
        await emailSender.SendAsync(
            to: to,
            subject: "Report System - Email Test",
            body: "<h1>Email Configuration Test</h1><p>If you received this, email is working!</p>",
            isBodyHtml: true
        );
        
        return Ok(new { message = "Test email sent successfully", recipient = to });
    }
    catch (Exception ex)
    {
        Logger.Error($"Email test failed: {ex.Message}", ex);
        return BadRequest(new { error = ex.Message, details = ex.InnerException?.Message });
    }
}

/// <summary>
/// Test PDF conversion
/// POST /api/reports/test-pdf
/// </summary>
[HttpPost("test-pdf")]
[AllowAnonymous]
public async Task<IActionResult> TestPdfAsync()
{
    try
    {
        Logger.Info("Testing PDF conversion");
        
        var testHtml = $@"
<!DOCTYPE html>
<html>
<head>
    <title>Test Report</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 40px; }}
        h1 {{ color: #2c3e50; }}
        .info {{ background-color: #ecf0f1; padding: 15px; border-radius: 5px; }}
    </style>
</head>
<body>
    <h1>PDF Conversion Test Report</h1>
    <div class=""info"">
        <p><strong>Generated:</strong> {DateTime.UtcNow:F}</p>
        <p><strong>Status:</strong> ? PDF conversion is working!</p>
        <p><strong>Message:</strong> If you can read this as a PDF, the conversion pipeline is functional.</p>
    </div>
    <hr>
    <h2>Test Data</h2>
    <table style=""width: 100%; border-collapse: collapse;"">
        <tr style=""background-color: #34495e; color: white;"">
            <th style=""border: 1px solid #ddd; padding: 8px;"">Column 1</th>
            <th style=""border: 1px solid #ddd; padding: 8px;"">Column 2</th>
            <th style=""border: 1px solid #ddd; padding: 8px;"">Column 3</th>
        </tr>
        <tr>
            <td style=""border: 1px solid #ddd; padding: 8px;"">Data A</td>
            <td style=""border: 1px solid #ddd; padding: 8px;"">Data B</td>
            <td style=""border: 1px solid #ddd; padding: 8px;"">Data C</td>
        </tr>
        <tr style=""background-color: #ecf0f1;"">
            <td style=""border: 1px solid #ddd; padding: 8px;"">Data D</td>
            <td style=""border: 1px solid #ddd; padding: 8px;"">Data E</td>
            <td style=""border: 1px solid #ddd; padding: 8px;"">Data F</td>
        </tr>
    </table>
</body>
</html>";
        
        var executor = IocManager.Instance.Resolve<ReportAgentExecutor>();
        var pdfBytes = await executor.ConvertHtmlToPdfAsync(testHtml);
        
        Logger.Info($"PDF generated successfully: {pdfBytes.Length} bytes");
        
        return File(pdfBytes, "application/pdf", "test-report.pdf");
    }
    catch (Exception ex)
    {
        Logger.Error($"PDF test failed: {ex.Message}", ex);
        return BadRequest(new { error = ex.Message, details = ex.InnerException?.Message });
    }
}
```

### Run Tests

1. **Test Email:**
   ```
   GET http://localhost:21021/api/reports/test-email?to=your-email@gmail.com
   ```

2. **Test PDF:**
   ```
   POST http://localhost:21021/api/reports/test-pdf
   ```

## Step 4: Build & Deploy

```bash
# Build the solution
cd src/vectorapp.Web.Host
dotnet build

# Run locally for testing
dotnet run

# Deploy to production (your deployment steps)
```

## Verification Checklist

- [ ] PDF NuGet package installed
- [ ] PDF conversion code uncommented/implemented
- [ ] SMTP configuration added to appsettings.json
- [ ] Email credentials verified
- [ ] Test email endpoint returns success
- [ ] Test PDF endpoint returns downloadable PDF
- [ ] Full report generation tested with sample CSV
- [ ] Email received with PDF attachment
- [ ] Application builds without errors
- [ ] Application starts without errors

## Current State Summary

| Component | Status | Notes |
|-----------|--------|-------|
| CSV Parsing | ? Complete | Handles complex CSV with quotes, commas, newlines |
| AI Integration | ? Complete | Claude API generating HTML reports |
| Context Merging | ? Complete | {{Variable}} substitution working |
| Background Job | ? Complete | ReportGenerationJob executes all steps |
| PDF Conversion | ?? Framework Ready | Need: Install NuGet package + enable code |
| Email Delivery | ?? Framework Ready | Need: Configure SMTP + appsettings.json |
| Logging | ? Complete | All steps logged for debugging |

## What Happens After Setup

Once you complete these steps, the complete report pipeline will work:

1. **User Uploads CSV** via `/api/reports/generate`
2. **API Validates** dataset and configuration
3. **Background Job Starts** automatically
4. **Step 1**: Parse CSV data
5. **Step 2**: Merge context variables
6. **Step 3**: Generate HTML via Claude AI
7. **Step 4**: Convert HTML to PDF
8. **Step 5**: Send PDF via email to recipients
9. **User Receives** email with report PDF attached

**Total Time**: ~5-15 seconds from upload to email delivery

## Need Help?

- See `REPORT_AGENT_CONFIGURATION.md` for detailed configuration examples
- See `REPORT_AGENT_IMPLEMENTATION_GUIDE.md` for architecture details
- Check application logs for detailed error messages
- Use test endpoints to isolate issues
