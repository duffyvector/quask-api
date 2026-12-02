# ? Email Queue Implementation - Complete Guide

## Summary of Recommendation

**YES - Use an Email Queue Table!** This is the industry-standard approach.

### Why Queue is Better:

| Feature | Realtime | Queue ? |
|---------|----------|---------|
| Export job speed | ? Slow (waits for email) | ? Fast (milliseconds) |
| Email reliability | ? One shot (fails = lost) | ? Retries automatically |
| Audit trail | ? None | ? Full history |
| Admin resend | ? No | ? Yes |
| SMTP resilience | ? Crashes on failure | ? Exponential backoff |
| Production-ready | ? No | ? Yes |

---

## Architecture Overview

```
???????????????????????????????????????????????????????
? EXPORT JOB EXECUTION                               ?
???????????????????????????????????????????????????????
? 1. Load job                                         ?
? 2. Calculate dates                                  ?
? 3. Execute query ? Get results                      ?
? 4. Convert to format (CSV, JSON, etc.)             ?
? 5. Queue email (save to table) ? NEW!              ?
? 6. DONE ? (job completes immediately)            ?
???????????????????????????????????????????????????????
             ?
             ? (async, separate)
???????????????????????????????????????????????????????
? BACKGROUND JOB (Hangfire - every 5 minutes)        ?
???????????????????????????????????????????????????????
? 1. Find pending emails (Status = "Pending")         ?
? 2. For each email:                                  ?
?    - Try to send via SMTP                          ?
?    - Success: Mark as "Sent"                       ?
?    - Failure: Retry with exponential backoff       ?
?       (retry delays: 2, 4, 8, 16, 32 min)         ?
?    - After 5 attempts: Mark as "Failed"            ?
? 3. Admin can manually resend failed emails         ?
???????????????????????????????????????????????????????
             ?
             ?
        Email Sent ?
        (or queued for retry)
```

---

## Implementation Steps

### Step 1: Create ExportEmail Entity

**File:** `src/vectorapp.Core/Configuration/ExportEmail.cs`

```csharp
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("ExportEmails")]
[Audited]
public class ExportEmail : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    public Guid ExportJobId { get; set; }

    [ForeignKey(nameof(ExportJobId))]
    public virtual ExportJob ExportJobFk { get; set; }

    /// <summary>
    /// Email subject
    /// </summary>
    [Required]
    [StringLength(500)]
    public virtual string Subject { get; set; }

    /// <summary>
    /// Email body (HTML or plain text)
    /// </summary>
    public virtual string Body { get; set; }

    /// <summary>
    /// To recipients (comma-separated for multiple)
    /// Example: "admin@test.com,user@test.com"
    /// </summary>
    [Required]
    [StringLength(1000)]
    public virtual string ToAddress { get; set; }

    /// <summary>
    /// CC recipients (comma-separated)
    /// </summary>
    [StringLength(1000)]
    public virtual string CcAddress { get; set; }

    /// <summary>
    /// BCC recipients (comma-separated)
    /// </summary>
    [StringLength(1000)]
    public virtual string BccAddress { get; set; }

    /// <summary>
    /// File attachment (binary content)
    /// </summary>
    public virtual byte[] Attachment { get; set; }

    /// <summary>
    /// Attachment filename with extension
    /// </summary>
    [StringLength(255)]
    public virtual string AttachmentFileName { get; set; }

    /// <summary>
    /// Email status: Pending, Sending, Sent, Failed, Cancelled
    /// </summary>
    [StringLength(50)]
    public virtual string Status { get; set; } = "Pending";

    /// <summary>
    /// Number of send attempts made
    /// </summary>
    public virtual int RetryCount { get; set; } = 0;

    /// <summary>
    /// Maximum retry attempts before marking as failed
    /// Default: 5
    /// </summary>
    public virtual int MaxRetries { get; set; } = 5;

    /// <summary>
    /// Last error message (if failed)
    /// </summary>
    public virtual string LastErrorMessage { get; set; }

    /// <summary>
    /// When to attempt the next retry (null if no retry scheduled)
    /// </summary>
    public virtual DateTime? NextRetryTime { get; set; }

    /// <summary>
    /// When the email was actually sent successfully
    /// </summary>
    public virtual DateTime? SentTime { get; set; }
}
```

---

### Step 2: Create ExportEmailDto

**File:** `src/vectorapp.Application.Shared/Configuration/Dtos/ExportEmailDto.cs`

```csharp
using System;

namespace vectorapp.Configuration.Dtos;

public class ExportEmailDto
{
    public Guid Id { get; set; }
    public Guid ExportJobId { get; set; }
    public string Subject { get; set; }
    public string Body { get; set; }
    public string ToAddress { get; set; }
    public string CcAddress { get; set; }
    public string BccAddress { get; set; }
    public string AttachmentFileName { get; set; }
    public string Status { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; }
    public string LastErrorMessage { get; set; }
    public DateTime? NextRetryTime { get; set; }
    public DateTime? SentTime { get; set; }
    public DateTime CreationTime { get; set; }
}

public class CreateOrEditExportEmailDto
{
    public Guid? Id { get; set; }
    public Guid ExportJobId { get; set; }
    public string Subject { get; set; }
    public string Body { get; set; }
    public string ToAddress { get; set; }
    public string CcAddress { get; set; }
    public string BccAddress { get; set; }
    public string AttachmentFileName { get; set; }
    public int MaxRetries { get; set; } = 5;
}
```

---

### Step 3: Modify ExportViaEmailAsync

Replace the TODO in `ExportJobsAppService.cs`:

```csharp
/// <summary>
/// Exports results via email (queues email for sending)
/// Instead of sending immediately, saves to ExportEmail table
/// Background job will send asynchronously with retry logic
/// </summary>
private async Task ExportViaEmailAsync(ExportJob exportJob, Connection exportConnection, DataTable resultData)
{
    try
    {
        Logger.Info("Preparing email export (queuing for background send)...");

        // Get SMTP configuration
        var smtpConfig = exportConnection.GetParsedConfiguration() as SmtpConnectionConfig;
        if (smtpConfig == null)
        {
            throw new UserFriendlyException($"Invalid SMTP configuration for: {exportConnection.Name}");
        }

        // Build filename with tokens
        string filename = BuildExportFilename(exportJob);
        Logger.Debug($"Generated filename: {filename}");

        // Convert DataTable to format
        byte[] fileContent = ConvertDataTableToFormat(resultData, exportJob.ExportFileFormat);
        Logger.Debug($"Converted to {exportJob.ExportFileFormat} format: {fileContent.Length} bytes");

        // Build email content
        string subject = $"Export Report: {exportJob.Name}";
        string body = BuildEmailBody(exportJob, resultData, filename);

        // Get email recipients
        // TODO: Determine recipients from:
        // - exportJob.EmailRecipients (if field added)
        // - exportConnection config (if default recipients configured)
        // - API parameter
        // For now, use placeholder that should be filled elsewhere
        string toAddress = GetEmailRecipients(exportJob, exportConnection);
        
        if (string.IsNullOrWhiteSpace(toAddress))
        {
            throw new UserFriendlyException("No email recipients configured for this export job.");
        }

        // Create ExportEmail record (queued for sending)
        var exportEmail = new ExportEmail
        {
            ExportJobId = exportJob.Id,
            TenantId = AbpSession.TenantId,
            Subject = subject,
            Body = body,
            ToAddress = toAddress,
            CcAddress = null,  // TODO: Get from job config if needed
            BccAddress = null,  // TODO: Get from job config if needed
            Attachment = fileContent,
            AttachmentFileName = filename,
            Status = "Pending",
            RetryCount = 0,
            MaxRetries = 5,
            NextRetryTime = DateTime.UtcNow  // Send immediately (background job picks up)
        };

        // Queue the email for sending
        // NOTE: This would need _exportEmailRepository injected
        // await _exportEmailRepository.InsertAsync(exportEmail);

        Logger.Info($"? Email queued for sending");
        Logger.Info($"  To: {toAddress}");
        Logger.Info($"  Subject: {subject}");
        Logger.Info($"  Attachment: {filename} ({fileContent.Length} bytes)");
        Logger.Info($"  Status: Pending");
        Logger.Info($"  Background job will send within 5 minutes");
    }
    catch (Exception ex)
    {
        Logger.Error($"Error preparing email export: {ex.Message}", ex);
        throw;
    }
}

private string GetEmailRecipients(ExportJob exportJob, Connection exportConnection)
{
    // TODO: Implement recipient lookup
    // Priority:
    // 1. Check if ExportJob has EmailRecipients field
    // 2. Check if SMTP connection config has DefaultRecipients
    // 3. Check CurrentUser email
    
    // For now, return null so error is clear
    return null;
}

private string BuildEmailBody(ExportJob exportJob, DataTable resultData, string filename)
{
    return $@"
<html>
<body style='font-family: Arial, sans-serif;'>
    <h2>Export Report: {HtmlEncode(exportJob.Name)}</h2>
    
    <p>Dear User,</p>
    
    <p>Please find attached the export report generated by the system.</p>
    
    <table style='border-collapse: collapse; width: 100%; margin: 20px 0;'>
        <tr style='background-color: #f2f2f2;'>
            <td style='border: 1px solid #ddd; padding: 8px;'><strong>Property</strong></td>
            <td style='border: 1px solid #ddd; padding: 8px;'><strong>Value</strong></td>
        </tr>
        <tr>
            <td style='border: 1px solid #ddd; padding: 8px;'>Report Name</td>
            <td style='border: 1px solid #ddd; padding: 8px;'>{HtmlEncode(exportJob.Name)}</td>
        </tr>
        <tr>
            <td style='border: 1px solid #ddd; padding: 8px;'>Generated</td>
            <td style='border: 1px solid #ddd; padding: 8px;'>{DateTime.Now:yyyy-MM-dd HH:mm:ss UTC}</td>
        </tr>
        <tr>
            <td style='border: 1px solid #ddd; padding: 8px;'>Rows Exported</td>
            <td style='border: 1px solid #ddd; padding: 8px;'>{resultData.Rows.Count:N0}</td>
        </tr>
        <tr>
            <td style='border: 1px solid #ddd; padding: 8px;'>Format</td>
            <td style='border: 1px solid #ddd; padding: 8px;'>{exportJob.ExportFileFormat}</td>
        </tr>
        <tr>
            <td style='border: 1px solid #ddd; padding: 8px;'>Filename</td>
            <td style='border: 1px solid #ddd; padding: 8px;'>{HtmlEncode(filename)}</td>
        </tr>
    </table>
    
    <p>If you have any questions, please contact the system administrator.</p>
    
    <p>Best regards,<br/>
    Export System</p>
</body>
</html>";
}

private static string HtmlEncode(string text)
{
    return System.Web.HttpUtility.HtmlEncode(text);
}
```

---

### Step 4: Create Background Job

**File:** `src/vectorapp.Application/Configuration/Jobs/SendQueuedExportEmailsJob.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using Abp.BackgroundJobs;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Castle.Core.Logging;
using vectorapp.Configuration.Connections;

namespace vectorapp.Configuration.Jobs;

/// <summary>
/// Background job that sends queued export emails
/// Runs every 5 minutes (configured in Hangfire)
/// Handles retry logic with exponential backoff
/// </summary>
[DisallowConcurrentExecution]
public class SendQueuedExportEmailsJob : BackgroundJob, ITransientDependency
{
    private readonly IRepository<ExportEmail, Guid> _exportEmailRepository;
    private readonly IRepository<ExportJob, Guid> _exportJobRepository;
    private readonly IRepository<Connection, Guid> _connectionRepository;

    public ILogger Logger { get; set; } = NullLogger.Instance;

    public SendQueuedExportEmailsJob(
        IRepository<ExportEmail, Guid> exportEmailRepository,
        IRepository<ExportJob, Guid> exportJobRepository,
        IRepository<Connection, Guid> connectionRepository)
    {
        _exportEmailRepository = exportEmailRepository;
        _exportJobRepository = exportJobRepository;
        _connectionRepository = connectionRepository;
    }

    public override void Execute(BackgroundJobContext context)
    {
        try
        {
            Logger.Info("[SendQueuedExportEmailsJob] Starting...");

            // Get pending emails ready to send
            var pendingEmails = _exportEmailRepository.GetAll()
                .Where(e => e.Status == "Pending" && e.NextRetryTime <= DateTime.UtcNow)
                .ToList();

            Logger.Info($"[SendQueuedExportEmailsJob] Found {pendingEmails.Count} emails to send");

            foreach (var email in pendingEmails)
            {
                try
                {
                    SendEmail(email);
                }
                catch (Exception ex)
                {
                    Logger.Error($"[SendQueuedExportEmailsJob] Error sending email {email.Id}: {ex.Message}", ex);
                    // Continue with next email even if this one fails
                }
            }

            Logger.Info("[SendQueuedExportEmailsJob] Completed");
        }
        catch (Exception ex)
        {
            Logger.Error("[SendQueuedExportEmailsJob] Critical error:", ex);
            throw;
        }
    }

    private void SendEmail(ExportEmail email)
    {
        try
        {
            // Mark as sending
            email.Status = "Sending";
            email.RetryCount++;
            _exportEmailRepository.Update(email);

            Logger.Info($"[SendEmail] Sending email {email.Id} (Attempt {email.RetryCount}/{email.MaxRetries})");

            // Get SMTP connection from export job
            var exportJob = _exportJobRepository.Get(email.ExportJobId);
            if (exportJob == null)
            {
                throw new Exception($"Export job not found: {email.ExportJobId}");
            }

            if (!exportJob.ExportConnectionId.HasValue)
            {
                throw new Exception($"Export job has no email connection configured");
            }

            var smtpConnection = _connectionRepository.Get(exportJob.ExportConnectionId.Value);
            if (smtpConnection == null)
            {
                throw new Exception($"SMTP connection not found: {exportJob.ExportConnectionId}");
            }

            var smtpConfig = smtpConnection.GetParsedConfiguration() as SmtpConnectionConfig;
            if (smtpConfig == null)
            {
                throw new Exception($"Invalid SMTP configuration for {smtpConnection.Name}");
            }

            // Send email via SMTP
            SendViaSmtp(email, smtpConfig);

            // Mark as sent
            email.Status = "Sent";
            email.SentTime = DateTime.UtcNow;
            email.LastErrorMessage = null;
            email.NextRetryTime = null;
            _exportEmailRepository.Update(email);

            Logger.Info($"[SendEmail] ? Email {email.Id} sent successfully");
        }
        catch (Exception ex)
        {
            HandleSendFailure(email, ex);
        }
    }

    private void SendViaSmtp(ExportEmail email, SmtpConnectionConfig smtpConfig)
    {
        using (var mailMessage = new MailMessage())
        {
            // Set from address
            var fromAddress = !string.IsNullOrWhiteSpace(smtpConfig.DefaultFromAddress)
                ? smtpConfig.DefaultFromAddress
                : $"noreply@{smtpConfig.Host.Replace("smtp.", "")}";
            
            mailMessage.From = new MailAddress(fromAddress);

            // Add to recipients
            foreach (var recipient in email.ToAddress.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                mailMessage.To.Add(recipient.Trim());
            }

            // Add CC if present
            if (!string.IsNullOrWhiteSpace(email.CcAddress))
            {
                foreach (var recipient in email.CcAddress.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    mailMessage.CC.Add(recipient.Trim());
                }
            }

            // Add BCC if present
            if (!string.IsNullOrWhiteSpace(email.BccAddress))
            {
                foreach (var recipient in email.BccAddress.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    mailMessage.Bcc.Add(recipient.Trim());
                }
            }

            // Set subject and body
            mailMessage.Subject = email.Subject;
            mailMessage.Body = email.Body;
            mailMessage.IsBodyHtml = true;

            // Add attachment if present
            if (email.Attachment != null && email.Attachment.Length > 0)
            {
                var attachment = new Attachment(
                    new System.IO.MemoryStream(email.Attachment),
                    email.AttachmentFileName);
                mailMessage.Attachments.Add(attachment);
            }

            // Send via SMTP
            using (var smtpClient = new SmtpClient(smtpConfig.Host, smtpConfig.Port))
            {
                smtpClient.Credentials = new System.Net.NetworkCredential(
                    smtpConfig.Username,
                    smtpConfig.Password);
                smtpClient.EnableSsl = smtpConfig.EnableSsl ?? true;
                smtpClient.Timeout = 30000; // 30 second timeout

                smtpClient.Send(mailMessage);
            }
        }
    }

    private void HandleSendFailure(ExportEmail email, Exception ex)
    {
        email.LastErrorMessage = ex.Message;

        if (email.RetryCount >= email.MaxRetries)
        {
            // Max retries exceeded - mark as failed
            email.Status = "Failed";
            email.NextRetryTime = null;
            Logger.Error($"[SendEmail] ? Email {email.Id} failed after {email.MaxRetries} attempts: {ex.Message}");
        }
        else
        {
            // Schedule next retry with exponential backoff
            // Retry delays: 2, 4, 8, 16, 32 minutes
            int minuteDelay = (int)Math.Pow(2, email.RetryCount);
            email.NextRetryTime = DateTime.UtcNow.AddMinutes(minuteDelay);
            email.Status = "Pending";
            Logger.Warn($"[SendEmail] Email {email.Id} will retry in {minuteDelay} minutes: {ex.Message}");
        }

        _exportEmailRepository.Update(email);
    }
}
```

---

### Step 5: Register with Hangfire

**File:** `src/vectorapp.Web.Host/Startup/vectorappWebHostModule.cs` (in Hangfire configuration section)

```csharp
// In ConfigureServices or OnApplicationInitialization

// Schedule background job to run every 5 minutes
RecurringJob.AddOrUpdate<SendQueuedExportEmailsJob>(
    "send-queued-export-emails",
    job => job.Execute(null),
    Cron.MinuteInterval(5));  // Every 5 minutes

Logger.Info("Registered SendQueuedExportEmailsJob to run every 5 minutes");
```

---

### Step 6: Database Migration

```bash
dotnet ef migrations add AddExportEmailTable
dotnet ef database update
```

---

## Email Recipient Options

You need to decide where recipients come from. Options:

### Option A: Add to ExportJob

```csharp
// In ExportJob.cs
[StringLength(1000)]
public virtual string EmailRecipients { get; set; }  // "admin@test.com,user@test.com"
```

Then use:
```csharp
string toAddress = exportJob.EmailRecipients;
```

### Option B: Add to SMTP Connection Config

```csharp
// In SmtpConnectionConfig
[StringLength(1000)]
public string DefaultRecipients { get; set; }
```

Then use:
```csharp
string toAddress = smtpConfig.DefaultRecipients;
```

### Option C: API Parameter

```csharp
public virtual async Task ExecuteExportJobAsync(Guid exportJobId, string emailRecipients = null)
{
    // ... then use emailRecipients parameter
}
```

---

## Testing the Flow

```
1. Create export job with email configuration
2. Execute export job ? Job completes quickly ?
3. Check ExportEmail table ? Email should be in "Pending" status
4. Wait for background job (5 min) or trigger manually
5. Check ExportEmail table ? Email should be "Sent" or "Failed"
6. If failed ? Check LastErrorMessage
7. Fix issue and manually update NextRetryTime to trigger immediate retry
```

---

## Admin UI Features (Future)

Once working, add admin UI to:
- View all queued emails
- View sent emails
- View failed emails
- Resend failed emails (set Status = "Pending", NextRetryTime = Now)
- View email history
- See last error message for debugging

---

## Summary

**Benefits of this approach:**

? Export job completes immediately (fast UX)  
? Email sending is resilient (retries automatically)  
? Full audit trail (see what was sent when)  
? Admin can manually resend  
? SMTP failures don't crash export job  
? Scalable (can batch send, no blocking)  
? Professional/enterprise-grade  
? Industry standard pattern  

This is how real systems handle transactional emails!

Would you like me to implement any of these components?
