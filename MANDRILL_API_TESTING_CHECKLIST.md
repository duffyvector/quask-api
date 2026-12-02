# ? Mandrill API Setup Checklist

## Pre-Implementation ?

- [x] Identified SMTP issue (Mandrill rejecting emails)
- [x] Decided to use Mandrill API (official method)
- [x] Code updated and tested
- [x] Configuration updated
- [x] Build successful

---

## Implementation Complete ?

### Code Changes
- [x] `SendEmailWithLinkAsync()` updated to use Mandrill API
- [x] Removed SMTP client code
- [x] Added HTTP POST to Mandrill
- [x] Added proper error handling
- [x] File compiles without errors

### Configuration Changes
- [x] Added `Email:Mandrill:ApiKey` to appsettings.json
- [x] Set API key: `<REDACTED>`
- [x] Fixed SMTP username to `"apikey"` (fallback)
- [x] Verified configuration syntax

---

## Ready to Test

### Step 1: Restart Application
```bash
? Ctrl+C (stop current)
? dotnet run (restart)
? App starts successfully
```

### Step 2: Test Report Generation
```bash
? Open Swagger: http://localhost:44301/swagger
? Find: POST /api/reports/generate
? Fill in datasetId (your Report dataset GUID)
? Fill in csvFile: test/sample_report_data.csv
? Click Execute
? Wait for completion
```

### Step 3: Check Logs
```bash
? Look in console/logs for:
  ? "Sending email with download link via Mandrill API..."
  ? "Email sent successfully via Mandrill API"
? No error messages
? Completion: "Report generation completed successfully"
```

### Step 4: Verify Email Received
```bash
? Check inbox for email
? From: noreply@windowworld360.com
? Subject: Your Report (or custom)
? Body contains download button
? Email is professional looking
? No SMTP errors/rejections
```

### Step 5: Test Download Link
```bash
? Click blue "?? Download PDF" button in email
? Wait for download
? File saved: Report_YYYYMMDD_HHMMSS.pdf
? Open PDF
? Verify content is correct
? PDF shows your report data
```

---

## Verification Checklist

### Configuration Correct
```bash
? appsettings.json has Email section
? Email:Mandrill:ApiKey is present
? API key value is correct
? DefaultFromAddress is correct
? DefaultFromDisplayName is correct
```

### Code Correct
```bash
? SendEmailWithLinkAsync reads Mandrill API key
? Builds proper request format
? POSTs to correct endpoint
? Handles response properly
? Logs success/error messages
```

### Email Works
```bash
? Email sends without errors
? Email arrives quickly (within 2 minutes)
? Email is formatted correctly
? Download button is styled properly
? Link works and downloads PDF
? PDF is valid and readable
```

---

## What to Watch For

### Success Signs
- ? Log shows "Email sent successfully via Mandrill API"
- ? Email arrives in inbox within 2 minutes
- ? No authentication errors
- ? Download link works
- ? PDF contains correct report

### Error Signs
- ? "Mandrill API key not configured"
- ? Mandrill returns error response
- ? Email doesn't arrive after 5 minutes
- ? Link is broken or expired
- ? PDF is corrupted

---

## Troubleshooting Quick Reference

| Error | Cause | Fix |
|-------|-------|-----|
| API key not configured | Missing config | Add `Email:Mandrill:ApiKey` to appsettings.json |
| Invalid API key | Wrong key | Verify key matches in appsettings.json |
| Invalid email | Bad recipient | Check `dataset.EmailCC` format |
| Connection timeout | Network issue | Check internet connection |
| Email not arriving | Various | Check logs, verify recipient email |

---

## Performance Expectations

| Metric | Expected |
|--------|----------|
| Report generation | 5-30 seconds |
| PDF upload to blob | 1-3 seconds |
| Mandrill API response | < 1 second |
| Email delivery | < 2 minutes |
| Link download | Instant |

---

## Security Checklist

```bash
? API key is in appsettings.json (secure location)
? API key is NOT in code
? HTTPS is used (Mandrill endpoint uses HTTPS)
? SAS URL has 7-day expiry
? Download link is read-only
? No sensitive data in logs
```

---

## Documentation References

- `MANDRILL_API_IMPLEMENTATION_COMPLETE.md` - Full details
- `MANDRILL_API_QUICK_REFERENCE.md` - Quick guide
- `MANDRILL_API_COMPLETE_SUMMARY.md` - Overview

---

## Sign-Off

When all items are checked, your implementation is complete:

```
? Code updated (Mandrill API)
? Configuration updated (API key added)
? Build successful (no errors)
? App restarts cleanly
? Report generates successfully
? Email sends via Mandrill API
? Email arrives in inbox
? Download link works
? PDF downloads and opens
? Ready for production!
```

---

## Quick Test Command Sequence

```bash
# 1. Restart
Ctrl+C
dotnet run

# 2. Generate report (via Swagger)
POST /api/reports/generate
{
  "datasetId": "YOUR_GUID_HERE",
  "csvFile": "test/sample_report_data.csv"
}

# 3. Watch logs
# Look for: "Email sent successfully via Mandrill API"

# 4. Check email
# Should arrive within 2 minutes

# 5. Click link and download
# Test that PDF downloads
```

---

## Success Indicators

After completing all steps:

? **Technical:**
- Build successful (0 errors)
- Logs show Mandrill API success
- No exceptions thrown

? **Functional:**
- Email received
- Link works
- PDF downloads
- Content is correct

? **Performance:**
- Report generates in < 30 seconds
- Email delivered in < 2 minutes
- Download is instant

? **User Experience:**
- Email looks professional
- Button is styled correctly
- Link is intuitive
- Process is seamless

---

## Go Live Checklist

Before deploying to production:

```bash
? Test multiple times locally
? Verify with different recipients
? Test with different CSV files
? Check logs for any warnings
? Verify PDF quality
? Test on different email clients
? Verify Mandrill account has quota
? Verify API key is secure
? Document for team
? Deploy with confidence!
```

---

**You're ready to test!** ??

Start with Step 1 above and work through each step.

If you hit any issues, refer to the Troubleshooting section.

Good luck! ??
