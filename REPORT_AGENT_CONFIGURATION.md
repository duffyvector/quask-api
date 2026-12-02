# Report Agent Configuration Guide

## Email Configuration (appsettings.json)

For the Report Agent to send emails with PDF attachments, configure SMTP settings in `appsettings.json`:

### Configuration Example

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
      "Address": "noreply@yourdomain.com",
      "DisplayName": "Report System"
    }
  }
}
```

### SMTP Providers

#### Gmail
```json
{
  "Email": {
    "Smtp": {
      "Host": "smtp.gmail.com",
      "Port": "587",
      "UserName": "your-email@gmail.com",
      "Password": "your-app-password"
    }
  }
}
```

**Note**: For Gmail, create an [App Password](https://support.google.com/accounts/answer/185833) instead of using your regular password.

#### Office 365 / Outlook
```json
{
  "Email": {
    "Smtp": {
      "Host": "smtp.office365.com",
      "Port": "587",
      "UserName": "your-email@company.com",
      "Password": "your-office365-password"
    }
  }
}
```

#### SendGrid
```json
{
  "Email": {
    "Smtp": {
      "Host": "smtp.sendgrid.net",
      "Port": "587",
      "UserName": "apikey",
      "Password": "your-sendgrid-api-key"
    }
  }
}
```

#### Amazon SES
```json
{
  "Email": {
    "Smtp": {
      "Host": "email-smtp.us-east-1.amazonaws.com",
      "Port": "587",
      "UserName": "your-ses-username",
      "Password": "your-ses-password"
    }
  }
}
```

#### Custom SMTP Server
```json
{
  "Email": {
    "Smtp": {
      "Host": "mail.yourdomain.com",
      "Port": "587",
      "UserName": "admin@yourdomain.com",
      "Password": "your-password"
    }
  }
}
```

## PDF Conversion Configuration

### Option 1: SelectPdf (Recommended)

#### Install Package
```bash
dotnet add package SelectPdf
```

#### Configure in appsettings.json
```json
{
  "SelectPdf": {
    "LicenseKey": "your-license-key-here"
  }
}
```

#### Update Startup (Program.cs or Startup.cs)
```csharp
// In ConfigureServices or wherever you configure services
SelectPdf.HtmlToDocument.SetLicenseKey(configuration["SelectPdf:LicenseKey"]);
```

#### Update ConvertHtmlToPdfAsync
Uncomment the SelectPdf code in `ReportAgentExecutor.cs` and remove the fallback implementation.

### Option 2: NReco.ImageGenerator (Cross-Platform)

#### Install Package
```bash
dotnet add package NReco.ImageGenerator
```

#### Update ConvertHtmlToPdfAsync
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

### Option 3: HtmlRenderer.Core (Free, Windows Only)

#### Install Package
```bash
dotnet add package HtmlRender.Core
```

#### Update ConvertHtmlToPdfAsync
```csharp
private async Task<byte[]> ConvertHtmlToPdfAsync(string htmlContent)
{
    try
    {
        var image = HtmlRender.RenderToImage(htmlContent);
        var pdfStream = new System.IO.MemoryStream();
        image.Save(pdfStream, System.Drawing.Imaging.ImageFormat.Png);
        return pdfStream.ToArray();
    }
    catch (Exception ex)
    {
        Logger.Error($"PDF conversion failed: {ex.Message}", ex);
        throw new UserFriendlyException("Failed to convert HTML to PDF.");
    }
}
```

### Option 4: iText7 (Feature-Rich, License Required)

#### Install Package
```bash
dotnet add package itext7
```

#### Update ConvertHtmlToPdfAsync
```csharp
private async Task<byte[]> ConvertHtmlToPdfAsync(string htmlContent)
{
    try
    {
        var pdfStream = new System.IO.MemoryStream();
        
        using (var writer = new PdfWriter(pdfStream))
        {
            using (var pdf = new PdfDocument(writer))
            {
                using (var document = new Document(pdf))
                {
                    var converter = new ConverterProperties();
                    HtmlConverter.ConvertToPdf(htmlContent, pdf, converter);
                }
            }
        }
        
        return pdfStream.ToArray();
    }
    catch (Exception ex)
    {
        Logger.Error($"PDF conversion failed: {ex.Message}", ex);
        throw new UserFriendlyException("Failed to convert HTML to PDF.");
    }
}
```

## Complete Full Configuration Example

```json
{
  "Email": {
    "Smtp": {
      "Host": "smtp.gmail.com",
      "Port": "587",
      "UserName": "reports@yourdomain.com",
      "Password": "your-app-password",
      "EnableSsl": true,
      "UseDefaultCredentials": false
    },
    "From": {
      "Address": "reports@yourdomain.com",
      "DisplayName": "Automated Report System"
    }
  },
  "SelectPdf": {
    "LicenseKey": "your-license-key"
  },
  "Report": {
    "MaxFileSize": 52428800,
    "TimeoutSeconds": 60,
    "EnableAttachments": true
  }
}
```

## Testing Configuration

### Test Email Connection

Create a simple test endpoint to verify email configuration:

```csharp
[HttpPost("api/reports/test-email")]
public async Task<IActionResult> TestEmailAsync()
{
    try
    {
        var emailSender = IocManager.Instance.Resolve<IEmailSender>();
        
        await emailSender.SendAsync(
            to: "test@example.com",
            subject: "Report System - Test Email",
            body: "If you received this, email is configured correctly!",
            isBodyHtml: true
        );
        
        return Ok(new { message = "Test email sent successfully" });
    }
    catch (Exception ex)
    {
        return BadRequest(new { error = ex.Message });
    }
}
```

### Test PDF Conversion

Create a simple test endpoint to verify PDF conversion:

```csharp
[HttpPost("api/reports/test-pdf")]
public async Task<IActionResult> TestPdfAsync()
{
    try
    {
        var testHtml = @"
<!DOCTYPE html>
<html>
<head>
    <title>Test Report</title>
    <style>
        body { font-family: Arial, sans-serif; }
        h1 { color: #333; }
    </style>
</head>
<body>
    <h1>Test PDF Report</h1>
    <p>If you can read this in PDF format, conversion is working!</p>
    <p>Generated at: {DateTime.UtcNow:F}</p>
</body>
</html>";
        
        var executor = IocManager.Instance.Resolve<ReportAgentExecutor>();
        var pdfBytes = await executor.ConvertHtmlToPdfAsync(testHtml);
        
        return File(pdfBytes, "application/pdf", "test-report.pdf");
    }
    catch (Exception ex)
    {
        return BadRequest(new { error = ex.Message });
    }
}
```

## Troubleshooting

### Email Not Sending

1. **Check SMTP Configuration**
   - Verify Host and Port are correct
   - Test with a simple SMTP test tool

2. **Authentication Issues**
   - Verify UserName and Password
   - Check if account has 2FA enabled (use app-specific password for Gmail)
   - Verify credentials have SMTP sending permission

3. **SSL/TLS Issues**
   - Try Port 465 with SSL or Port 587 with TLS
   - Check firewall/proxy rules

4. **Logs**
   - Check application logs for detailed error messages
   - Look for "Email sending failed" messages

### PDF Conversion Not Working

1. **SelectPdf Not Found**
   - Ensure NuGet package is installed: `dotnet add package SelectPdf`
   - Verify license key is set

2. **HTML Issues**
   - Ensure HTML is valid and complete (starts with <!DOCTYPE html>)
   - Check for unsupported CSS features
   - Verify all resources (images, fonts) are inline or accessible

3. **Memory Issues**
   - For large PDFs, increase timeout in configuration
   - Consider implementing streaming for very large files

## Security Best Practices

### Email Configuration
- **Never** commit passwords to version control
- Use environment variables or Azure Key Vault for sensitive data:

```json
{
  "Email": {
    "Smtp": {
      "Host": "smtp.gmail.com",
      "Port": "587",
      "UserName": "${EMAIL_USERNAME}",
      "Password": "${EMAIL_PASSWORD}"
    }
  }
}
```

### Access Control
- Restrict report generation to authorized users only
- Audit who generates reports
- Log all email deliveries

### Data Protection
- Use HTTPS for all API endpoints
- Encrypt PDFs if containing sensitive data
- Implement rate limiting on report API

## Performance Tuning

### Email
```json
{
  "Email": {
    "Smtp": {
      "Timeout": 30000,
      "MaxRetries": 3,
      "BatchSize": 10
    }
  }
}
```

### PDF Conversion
```json
{
  "SelectPdf": {
    "ConvertTimeout": 30,
    "MaxConcurrentConversions": 5,
    "CacheLicenseKey": true
  }
}
```

## Production Checklist

- [ ] Email SMTP configured and tested
- [ ] PDF conversion library installed and licensed
- [ ] Sensitive credentials in environment variables
- [ ] Email rate limiting implemented
- [ ] Error logging and monitoring enabled
- [ ] Database backup before production deployment
- [ ] Load testing completed
- [ ] Security audit completed
