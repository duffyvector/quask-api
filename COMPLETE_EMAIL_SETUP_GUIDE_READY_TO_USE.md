# ?? COMPLETE: Email Configuration Guide - Ready to Use

## The Situation

? Your report generation is working perfectly
? Reports are being generated successfully  
? PDFs are being created correctly
? **BUT emails are NOT being sent**

**Why?** Your `appsettings.json` is missing the email/SMTP configuration.

---

## The Solution: Add One Configuration Section

You need to add email configuration to your `appsettings.json`. No code changes needed!

---

## For the Impatient (30 Seconds)

### 1. Open this file:
```
src/vectorapp.Web.Host/appsettings.json
```

### 2. Find this line:
```json
  "Swagger": {
    "ShowSummaries": false
  },
```

### 3. Add this AFTER it (before "AI"):
```json
  "Email": {
    "DefaultFromAddress": "your-email@gmail.com",
    "DefaultFromDisplayName": "Report Generator",
    "Smtp": {
      "Host": "smtp.gmail.com",
      "Port": 587,
      "UserName": "your-email@gmail.com",
      "Password": "your-app-password",
      "Domain": "",
      "EnableSsl": true,
      "UseDefaultCredentials": false
    }
  },
```

### 4. Replace the values:
- `your-email@gmail.com` ? Your actual Gmail
- `your-app-password` ? Your 16-character Gmail app password

### 5. Restart:
```bash
Ctrl+C
dotnet run
```

### 6. Test in Swagger
POST /api/reports/generate ? Email arrives ?

---

## Gmail Setup (Recommended for Testing)

### Get Your App Password (2 minutes)

1. Go to https://myaccount.google.com/security
2. Under "Signing in to Google"
3. Enable "2-Step Verification" (if not already on)
4. Look for "App passwords" (appears after 2FA is on)
5. Select "Mail" and "Windows Computer"
6. Google generates a **16-character password**
7. **Copy it** (note the spaces)

### Example:
```
Gmail:       john.doe@gmail.com
App Password: abcd efgh ijkl mnop

Use in config:
"UserName": "john.doe@gmail.com",
"Password": "abcd efgh ijkl mnop",
```

---

## Alternative Providers

### Office 365
```json
"Email": {
  "DefaultFromAddress": "your-email@company.com",
  "DefaultFromDisplayName": "Report Generator",
  "Smtp": {
    "Host": "smtp.office365.com",
    "Port": 587,
    "UserName": "your-email@company.com",
    "Password": "your-password",
    "Domain": "",
    "EnableSsl": true,
    "UseDefaultCredentials": false
  }
}
```

### SendGrid
```json
"Email": {
  "DefaultFromAddress": "noreply@yourapp.com",
  "DefaultFromDisplayName": "Report Generator",
  "Smtp": {
    "Host": "smtp.sendgrid.net",
    "Port": 587,
    "UserName": "apikey",
    "Password": "SG.your_sendgrid_api_key",
    "Domain": "",
    "EnableSsl": true,
    "UseDefaultCredentials": false
  }
}
```

---

## After Adding & Restarting

### In Your Logs
You should see:
```
INFO: Sending email to recipient@company.com
INFO: Report sent successfully
```

### In Your Email Inbox
- **From**: Your configured email address
- **Subject**: From your dataset's EmailSubject
- **Attachment**: PDF report

---

## Detailed Guides

| Document | Content |
|----------|---------|
| `EXACT_JSON_EMAIL_CONFIG.md` | Copy-paste ready JSON blocks |
| `QUICK_EMAIL_CONFIG_SETUP.md` | Quick Gmail setup |
| `VISUAL_EMAIL_SETUP_GUIDE.md` | Visual diagrams and flowcharts |
| `EMAIL_SMTP_CONFIGURATION_SETUP.md` | Complete detailed guide with all providers |

---

## Troubleshooting

### Email Still Not Sending?

**Check 1: Config Added Correctly?**
- Is the "Email" section in appsettings.json?
- Is it between "Swagger" and "AI"?
- No JSON syntax errors?

**Check 2: App Restarted?**
- Did you restart the app after changing appsettings.json?
- ABP reads config on startup only

**Check 3: Credentials Correct?**
- Gmail: Using 16-char app password (not regular password)?
- Office 365: Username and password correct?
- SendGrid: Using API key as password?

**Check 4: Dataset Configured?**
- Is your dataset's `EmailCC` field filled?
- Does it have a valid email address?

### Gmail Says "Invalid Credentials"?

? Wrong: Using your regular Gmail password
? Right: Using 16-character app password from Step 2

Get a new one:
1. Go to https://myaccount.google.com/apppasswords
2. Select "Mail" and "Windows Computer"
3. Copy the new 16-character password

### Timeout or Connection Error?

- Check firewall allows port 587 outbound
- Try with Office 365 (different port/host) to test
- Check internet connection

### Other Errors?

- Check app logs in `src/vectorapp.Web.Host/logs/`
- Look for email-related error messages
- Verify SMTP host is correct for your provider

---

## How It Works

```
1. You generate report in Swagger
   POST /api/reports/generate
            ?
2. ReportGenerationJob executes
   ?? Generates HTML report
   ?? Converts to PDF
   ?? Sends email
            ?
3. Email service reads config
   ?? Host: smtp.gmail.com
   ?? Port: 587
   ?? UserName: your-email@gmail.com
   ?? Password: your-app-password
            ?
4. Connects to SMTP server
   ?? Authenticates
   ?? Sends email with PDF
   ?? Logs success
            ?
5. Email arrives in inbox
   ? Report received!
```

---

## Verification Checklist

- [ ] Email section added to appsettings.json
- [ ] Email section placed between "Swagger" and "AI"
- [ ] DefaultFromAddress filled in
- [ ] DefaultFromDisplayName filled in
- [ ] Smtp.Host set to correct SMTP server
- [ ] Smtp.Port set to 587
- [ ] Smtp.UserName filled in
- [ ] Smtp.Password filled in (Gmail app password, not regular password)
- [ ] Smtp.Domain left empty
- [ ] Smtp.EnableSsl set to true
- [ ] Smtp.UseDefaultCredentials set to false
- [ ] JSON syntax is valid (commas, quotes, braces)
- [ ] File saved
- [ ] Application restarted
- [ ] Test report generated
- [ ] Email received in inbox

---

## What Each Field Does

| Field | Purpose | Example |
|-------|---------|---------|
| `DefaultFromAddress` | Email address that sends the report | john@gmail.com |
| `DefaultFromDisplayName` | Name that appears in "From" field | Report Generator |
| `Host` | SMTP server address | smtp.gmail.com |
| `Port` | Connection port (usually 587) | 587 |
| `UserName` | Username for SMTP authentication | john@gmail.com |
| `Password` | Password for SMTP authentication | 16-char app password |
| `Domain` | SMTP domain (usually blank) | "" |
| `EnableSsl` | Use encryption | true |
| `UseDefaultCredentials` | Use Windows login | false |

---

## Next Steps

1. **Choose your email provider**
   - Gmail (easiest for testing)
   - Office 365
   - SendGrid

2. **Get credentials**
   - Gmail: 16-character app password
   - Office 365: your password
   - SendGrid: your API key

3. **Add to appsettings.json**
   - Copy the config block
   - Fill in your values
   - Save the file

4. **Restart application**
   - Stop current app
   - Run `dotnet run`

5. **Test**
   - Generate report in Swagger
   - Check inbox for email
   - Verify PDF attachment is there

6. **Done!** ???

---

## Support Documents

These additional documents are available for reference:

- **`EXACT_JSON_EMAIL_CONFIG.md`** - Ready-to-copy JSON configurations
- **`QUICK_EMAIL_CONFIG_SETUP.md`** - Quick reference for Gmail
- **`VISUAL_EMAIL_SETUP_GUIDE.md`** - Visual step-by-step diagrams
- **`EMAIL_SMTP_CONFIGURATION_SETUP.md`** - Comprehensive guide with all details
- **`EMAIL_CONFIG_SUMMARY.md`** - Quick problem/solution summary

---

## FAQ

**Q: Do I need to change any code?**
A: No! Just add configuration to appsettings.json

**Q: Which email provider should I use?**
A: Gmail for development/testing. Office 365 or SendGrid for production.

**Q: How long does it take to set up?**
A: 5-10 minutes total (including getting app password)

**Q: What if I forget to restart the app?**
A: The new config won't be loaded. ABP reads config on startup only.

**Q: Is my password/API key safe?**
A: For production, use environment variables or Azure Key Vault instead of appsettings.json

**Q: Can I use multiple email addresses?**
A: No, but you can send to multiple recipients in the EmailCC field

---

**You're all set! Add the configuration and your emails will start sending.** ???
