# ?? PHASE 2: EMAIL RECIPIENTS & HANGFIRE SETUP

## Status: ? Phase 1 Complete ? ? Phase 2 Ready

You now have a working email queue system. Phase 2 makes it actually send emails by:
1. Configuring where email recipients come from
2. Registering the background job with Hangfire

**Estimated Time: 1.5 hours**

---

## Step 1: Add EmailRecipients to ExportJob (30 min)

### 1a. Update ExportJob Entity

**File:** `src/vectorapp.Core/Configuration/ExportJob.cs`

Find this line in the ExportJob class:
```csharp
public virtual bool IsActive { get; set; } = true;
}
```

Replace with:
```csharp
public virtual bool IsActive { get; set; } = true;

/// <summary>
/// Email recipients to send export report to
/// Comma-separated for multiple recipients
/// Example: "admin@company.com,user@company.com"
/// </summary>
[StringLength(1000)]
public virtual string EmailRecipients { get; set; }
}
```

### 1b. Update ExportJobDto

**File:** `src/vectorapp.Application.Shared/Configuration/Dtos/ExportJobDto.cs`

Add after other properties:
```csharp
public string ExportFileFormat { get; set; }

public string ExportFilename { get; set; }

/// <summary>
/// Email recipients for export report
/// </summary>
public string EmailRecipients { get; set; }
```

### 1c. Update CreateOrEditExportJobDto

**File:** `src/vectorapp.Application.Shared/Configuration/Dtos/CreateOrEditExportJobDto.cs`

Add after other properties:
```csharp
public string ExportFileFormat { get; set; }

public string ExportFilename { get; set; }

/// <summary>
/// Email recipients for export report
/// </summary>
[StringLength(1000)]
public string EmailRecipients { get; set; }
```

### 1d. Create Database Migration

In Package Manager Console or Terminal:

```bash
cd src/vectorapp.EntityFrameworkCore

# Create migration
dotnet ef migrations add AddEmailRecipientsToExportJob

# Apply migration
dotnet ef database update

# Back to root
cd ../..
```

### 1e. Update GetEmailRecipients() Method

**File:** `src/vectorapp.Application/Configuration/ExportJobsAppService.cs`

Find this method:
```csharp
private string GetEmailRecipients(ExportJob exportJob, Connection exportConnection)
{
    // TODO: Implement recipient lookup
    // For now, return null so error is clear
    return null;
}
```

Replace with:
```csharp
private string GetEmailRecipients(ExportJob exportJob, Connection exportConnection)
{
    // Priority order for getting recipients:
    
    // 1. Check if ExportJob has EmailRecipients configured
    if (!string.IsNullOrWhiteSpace(exportJob.EmailRecipients))
    {
        Logger.Info($"Using EmailRecipients from job: {exportJob.EmailRecipients}");
        return exportJob.EmailRecipients;
    }

    // 2. Fallback to current user email
    if (CurrentUser?.EmailAddress != null)
    {
        Logger.Info($"Using current user email: {CurrentUser.EmailAddress}");
        return CurrentUser.EmailAddress;
    }

    // 3. No recipients found
    Logger.Warn("No email recipients found");
    return null;
}
```

---

## Step 2: Register Hangfire Job (15 min)

### Find Your Hangfire Setup

Look for the file where Hangfire is configured. Common locations:
- `src/vectorapp.Web.Host/Startup/vectorappWebHostModule.cs` (if using ABP Modules)
- `src/vectorapp.Web.Host/Startup.cs` (if using traditional startup)
- `Program.cs` (if .NET 6+)

### Add This Code

Find the method where Hangfire is configured (look for `BackgroundJobServer`, `UseHangfireServer`, or similar).

Add this code to register the recurring job:

```csharp
// At the top of the file, add using:
using Hangfire;
using vectorapp.Configuration.Jobs;

// In your configuration method (example shows typical ABP pattern):
public override void PostInitialize()
{
    base.PostInitialize();

    // ... existing code ...

    // Register the email sending job to run every 5 minutes
    RecurringJob.AddOrUpdate<SendQueuedEmailsJob>(
        "send-queued-emails",
        job => job.SendQueuedEmails(),
        Cron.MinuteInterval(5));  // Every 5 minutes

    Logger.Info("[Hangfire] Registered SendQueuedEmailsJob to run every 5 minutes");
}
```

**Alternative pattern** (if you use a Hangfire configuration class):

```csharp
public class HangfireConfiguration
{
    public static void Configure(IRecurringJobManager recurringJobManager)
    {
        // Register the email sending job
        recurringJobManager.AddOrUpdate<SendQueuedEmailsJob>(
            "send-queued-emails",
            job => job.SendQueuedEmails(),
            Cron.MinuteInterval(5));

        System.Diagnostics.Debug.WriteLine("[Hangfire] Registered SendQueuedEmailsJob");
    }
}
```

### Verify Registration

After adding the code:
1. Rebuild solution
2. Run application
3. Check Hangfire Dashboard (usually at `http://localhost/hangfire`)
4. Look for `send-queued-emails` in the Recurring Jobs list

---

## Step 3: Build and Test (20 min)

### Build Solution

```bash
dotnet clean
dotnet build

# Should show: Build successful (0 errors, 0 warnings)
```

### Manual Test

1. **Create an Export Job** with EmailRecipients set:
   - Go to: Admin ? Configuration ? Export Jobs ? Create
   - Name: "Test Email Export"
   - EmailRecipients: "your@email.com"
   - Select SMTP connection for ExportConnection
   - Set query and other required fields
   - Save

2. **Execute the Export Job**:
   - Click Execute button or API call:
   ```
   POST /api/export-jobs/execute?exportJobId=<job-id>
   ```
   - Should complete in ~1 second

3. **Check EmailQueue Table**:
   ```sql
   SELECT TOP 1 * FROM EmailQueues 
   ORDER BY CreationTime DESC
   
   -- Expected:
   -- Status: "Pending"
   -- EmailTo: "your@email.com"
   -- Subject: "Export Report: Test Email Export"
   ```

4. **Wait for Background Job**:
   - Option A: Wait 5 minutes for Hangfire to run
   - Option B: Manually trigger via Hangfire Dashboard
   - Option C: Call the job directly in a test

5. **Check Email Arrives**:
   - Check your inbox for the email
   - Subject should be: "Export Report: Test Email Export"
   - Attachment: CSV file with export data

6. **Verify Success**:
   ```sql
   SELECT TOP 1 * FROM EmailQueues 
   ORDER BY CreationTime DESC
   
   -- Expected:
   -- Status: "Sent"
   -- SentDtm: <current datetime>
   -- ErrorMessage: NULL
   ```

---

## Step 4: Verify Retry Logic (10 min)

### Disable SMTP to Test Retry

1. Temporarily break SMTP connection
2. Execute export job
3. Check Hangfire job output
4. Email should show Status = "Pending" with:
   - RetryCount = 1
   - NextRetryTime = NOW + 2 minutes

5. Restore SMTP connection
6. Wait or manually trigger next Hangfire run
7. Email should send successfully on retry

---

## Step 5: Enable for Production (5 min)

Once tested and working:

1. **Configure Email Recipients** in all export jobs
2. **Monitor Hangfire Dashboard** for job status
3. **Set up email alerts** (optional):
   - Monitor failed emails
   - Alert admin on too many failures
   - Log emails to audit system

---

## Troubleshooting

### Build Errors

**Error: "Cannot convert type"**
- Make sure DTOs have the new EmailRecipients property
- Rebuild after adding to entity

**Error: "Migration not applied"**
- Run: `dotnet ef database update`
- Check connection string is correct

### Hangfire Issues

**Job Not Running**
- Check Hangfire Server is running
- Check Hangfire Dashboard for errors
- Verify job is in "Recurring Jobs" list

**Job Running But Emails Not Sending**
- Check SMTP connection is valid
- Check email recipients are in correct format
- Look at ErrorMessage field in EmailQueue

**Emails Stuck in "Pending"**
- Check NextRetryTime is not in future
- Manually set NextRetryTime = GETDATE() to retry immediately

### Email Not Arriving

**In "Pending" Status**
- Check EmailQueue table
- May need to wait for next Hangfire run
- Or manually trigger background job

**In "Sent" Status But Not Received**
- Check SMTP logs
- May be in spam folder
- Check email address is correct

**In "Failed" Status**
- Check ErrorMessage field for details
- Fix the issue (SMTP auth, host, port, etc.)
- Resend by setting Status="Pending"

---

## Quick Commands Reference

```bash
# Phase 2 Setup Commands

# 1. Create migration
cd src/vectorapp.EntityFrameworkCore
dotnet ef migrations add AddEmailRecipientsToExportJob

# 2. Apply migration
dotnet ef database update

# 3. Go back to root
cd ../..

# 4. Rebuild
dotnet clean
dotnet build

# 5. Run application
dotnet run

# 6. Check Hangfire Dashboard
# Navigate to: http://localhost/hangfire
```

---

## Files to Modify Summary

| File | Action | Lines |
|------|--------|-------|
| ExportJob.cs | Add EmailRecipients field | 3-5 |
| ExportJobDto.cs | Add EmailRecipients property | 2 |
| CreateOrEditExportJobDto.cs | Add EmailRecipients property | 3 |
| ExportJobsAppService.cs | Implement GetEmailRecipients() | 10 |
| HangfireModule.cs (or similar) | Register SendQueuedEmailsJob | 5-10 |

---

## Database Migration Command

```bash
# The migration will create:
ALTER TABLE ExportJobs 
ADD EmailRecipients NVARCHAR(1000) NULL;

# You can verify this was created by checking:
# - src/vectorapp.EntityFrameworkCore/Migrations/ folder
# - New migration file should show AddEmailRecipientsToExportJob
```

---

## Expected Results After Phase 2

? Export jobs can specify email recipients  
? Email recipients configured per job  
? Hangfire background job runs every 5 minutes  
? Emails queue and send automatically  
? Retries work with exponential backoff  
? Admin can see email status in EmailQueue table  

---

## What Happens When You Execute an Export Job

```
1. User clicks "Execute" on Export Job
2. ExportJobsAppService.ExecuteExportJobAsync() runs
3. Query executes against ImportConnection
4. Results converted to CSV/JSON/etc
5. ExportViaEmailAsync() called
6. Email queued with EmailRecipients from job
7. EmailQueue record created with Status="Pending"
8. Export job returns SUCCESS (< 1 second) ?

5 minutes later (Hangfire):
9. SendQueuedEmailsJob.SendQueuedEmails() runs
10. Finds pending emails
11. Sends via SMTP
12. Updates Status to "Sent" or "Failed"
13. If failed, schedules retry

Email Result:
? Sent successfully ? User receives email
?? Failed ? Retries automatically
? Max retries ? Admin can manually resend
```

---

## Next: Phase 3 (Optional)

Once Phase 2 is working, you can optionally:
- Create admin UI to view/manage emails
- Add email attachment support
- Add email templates
- Add bulk resend functionality
- Add email analytics dashboard

But Phase 2 completion means:
**? Emails are automatically queued and sent with retry logic!**

---

## Ready to Start?

1. ? Phase 1: Complete (email infrastructure)
2. ? Phase 2: Follow the steps above (email recipients + Hangfire)
3. ?? Phase 2: Test end-to-end
4. ? Phase 2 Complete: Emails work!

**Estimated time: 1.5 hours to full email automation!** ??

---

Good luck! Let me know if you hit any issues! ??
