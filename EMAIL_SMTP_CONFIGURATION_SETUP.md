# ?? Email/SMTP Configuration for ABP - Complete Setup Guide

## Problem: Email Not Sending

You're missing the **Email configuration** in `appsettings.json`. ABP needs SMTP settings to send emails.

---

## Solution: Add Email Configuration to appsettings.json

### Current Status
? **Your appsettings.json has NO email configuration**

### What to Add

Add this section to your `appsettings.json` (after the "AI" section, before "Embedding"):

#### Option 1: Using Gmail SMTP (Easiest for Testing)

```json
"Email": {
  "DefaultFromAddress": "your-email@gmail.com",
  "DefaultFromDisplayName": "Your App Name",
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "UserName": "your-email@gmail.com",
    "Password": "your-app-password",
    "Domain": "",
    "EnableSsl": true,
    "UseDefaultCredentials": false
  }
}
```

#### Option 2: Using Office 365 SMTP

```json
"Email": {
  "DefaultFromAddress": "noreply@company.com",
  "DefaultFromDisplayName": "Your App",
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

#### Option 3: Using SendGrid

```json
"Email": {
  "DefaultFromAddress": "noreply@yourapp.com",
  "DefaultFromDisplayName": "Your App",
  "Smtp": {
    "Host": "smtp.sendgrid.net",
    "Port": 587,
    "UserName": "apikey",
    "Password": "SG.your-sendgrid-api-key",
    "Domain": "",
    "EnableSsl": true,
    "UseDefaultCredentials": false
  }
}
```

#### Option 4: Using MailKit/Local Development

```json
"Email": {
  "DefaultFromAddress": "test@localhost.com",
  "DefaultFromDisplayName": "Test App",
  "Smtp": {
    "Host": "localhost",
    "Port": 1025,
    "UserName": "",
    "Password": "",
    "Domain": "",
    "EnableSsl": false,
    "UseDefaultCredentials": false
  }
}
```

---

## How Your Config Should Look

Here's where to place it in your `appsettings.json`:

```json
{
  "ConnectionStrings": { ... },
  "AzureBlob": { ... },
  "Dataset": { ... },
  "AbpZeroLicenseCode": "...",
  "Abp": { ... },
  "App": { ... },
  "Authentication": { ... },
  "Configuration": { ... },
  "Twilio": { ... },
  "Recaptcha": { ... },
  "OpenIddict": { ... },
  "Payment": { ... },
  "HealthChecks": { ... },
  "KestrelServer": { ... },
  "Swagger": { ... },
  "AI": { ... },
  
  "Email": {                          ? ADD THIS SECTION
    "DefaultFromAddress": "...",
    "DefaultFromDisplayName": "...",
    "Smtp": {
      "Host": "...",
      "Port": ...,
      "UserName": "...",
      "Password": "...",
      "Domain": "",
      "EnableSsl": true,
      "UseDefaultCredentials": false
    }
  },
  
  "Embedding": { ... },
  "KnownEmbeddingProviders": { ... },
  "Scheduling": { ... },
  "PostalCodes": { ... }
}
```

---

## Gmail Setup (Recommended for Testing)

### Step 1: Enable 2-Factor Authentication
1. Go to https://myaccount.google.com
2. Click "Security" in left menu
3. Enable "2-Step Verification"

### Step 2: Create App Password
1. Go back to Security settings
2. Look for "App passwords" (only shows if 2FA is enabled)
3. Select "Mail" and "Windows Computer"
4. Google generates a 16-character password
5. **Copy this password** - use it in appsettings.json

### Step 3: Add to appsettings.json
```json
"Email": {
  "DefaultFromAddress": "your-email@gmail.com",
  "DefaultFromDisplayName": "Report Generator",
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "UserName": "your-email@gmail.com",
    "Password": "xxxx xxxx xxxx xxxx",  ? Your 16-char app password
    "Domain": "",
    "EnableSsl": true,
    "UseDefaultCredentials": false
  }
}
```

---

## Office 365 Setup

### SMTP Details
- **Host**: smtp.office365.com
- **Port**: 587
- **Username**: Your Office 365 email
- **Password**: Your Office 365 password
- **SSL**: true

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

---

## SendGrid Setup

### Step 1: Create SendGrid Account
1. Go to https://sendgrid.com
2. Create free account
3. Create API key (Settings ? API Keys)

### Step 2: Add to appsettings.json
```json
"Email": {
  "DefaultFromAddress": "your-verified-email@company.com",
  "DefaultFromDisplayName": "Report Generator",
  "Smtp": {
    "Host": "smtp.sendgrid.net",
    "Port": 587,
    "UserName": "apikey",
    "Password": "SG.your_api_key_here",
    "Domain": "",
    "EnableSsl": true,
    "UseDefaultCredentials": false
  }
}
```

---

## Configuration Reference

| Field | Purpose | Example |
|-------|---------|---------|
| `DefaultFromAddress` | Email address reports sent from | your-email@gmail.com |
| `DefaultFromDisplayName` | Display name in "From" field | Report Generator |
| `Host` | SMTP server hostname | smtp.gmail.com |
| `Port` | SMTP port (usually 25, 465, or 587) | 587 |
| `UserName` | SMTP authentication username | your-email@gmail.com |
| `Password` | SMTP authentication password | app-password or regular password |
| `Domain` | SMTP domain (usually empty) | "" |
| `EnableSsl` | Use SSL/TLS encryption | true |
| `UseDefaultCredentials` | Use Windows credentials | false |

---

## Common Port Numbers

| Port | Protocol | Usage |
|------|----------|-------|
| 25 | SMTP | Old, rarely used |
| 465 | SMTPS | SSL from start |
| 587 | SMTP+STARTTLS | Recommended (most servers) |
| 2525 | Alternative | Some providers |

---

## Test Procedure

### Step 1: Add Config to appsettings.json
Use one of the options above (Gmail recommended for testing)

### Step 2: Restart Application
```bash
# Stop current app
Ctrl+C

# Restart
dotnet run
```

### Step 3: Generate a Report in Swagger
1. Go to http://localhost:44301/swagger
2. POST /api/reports/generate
3. Fill fields:
   - datasetId: Your Report dataset GUID
   - csvFile: test/sample_report_data.csv
4. Click Execute

### Step 4: Check for Email
- Check the inbox for the email address in `Dataset.EmailCC`
- Should arrive within 30 seconds
- Check spam folder if not in inbox

### Step 5: Check Logs
Look for these log entries:
```
INFO: ReportGenerationJob starting for dataset...
INFO: Found dataset '...' with AgentType 'Report'
INFO: Step 4: Sending email to ...
INFO: Report sent successfully to: xxx@gmail.com
```

---

## Troubleshooting

### Email Not Sending

| Issue | Cause | Fix |
|-------|-------|-----|
| No error but email not sent | SMTP not configured | Add Email section to appsettings |
| "Connection refused" | Wrong SMTP host/port | Verify host and port |
| "Invalid login" | Wrong username/password | Verify credentials |
| "SSL error" | EnableSsl mismatch | Check if port 587 needs SSL=true |
| "Timeout" | Firewall blocking | Check firewall rules |

### Gmail Issues

| Error | Solution |
|-------|----------|
| "Login attempt blocked" | Enable "Less secure app access" (deprecated) or use App Password (recommended) |
| "Invalid credentials" | Use 16-char app password, not regular password |
| "Username and password not accepted" | Make sure you added app password from Step 2 |

### Office 365 Issues

| Error | Solution |
|-------|----------|
| "Authentication failed" | Verify email and password are correct |
| "TLS version not supported" | Update .NET framework or use different port |
| "Connection timeout" | Check firewall, may need to open port 587 |

---

## How ABP Uses This Config

When ReportGenerationJob sends an email:

```
ReportGenerationJob.Execute()
    ?
ReportAgentExecutor.GenerateReportAsync()
    ?
EmailSender (ABP built-in service)
    ?? Reads Email config from appsettings
    ?? Connects to SMTP server
    ?? Sends email with PDF attachment
    ?? Logs result
```

---

## Production Best Practices

### Don't Put Passwords in appsettings.json

For production, use **Azure Key Vault** or **environment variables**:

#### Using Environment Variables
```bash
# Windows
SET Email__Smtp__Password=your-actual-password

# Linux
export Email__Smtp__Password=your-actual-password
```

#### In Code
ABP reads from environment automatically using double-underscore syntax.

#### In appsettings.json (Development Only)
```json
"Email": {
  "Smtp": {
    "Password": "${Email_Smtp_Password}"
  }
}
```

---

## Next Steps

1. ? Choose your email provider (Gmail recommended for testing)
2. ? Get credentials (App password for Gmail, API key for SendGrid, etc.)
3. ? Add Email section to appsettings.json
4. ? Restart application
5. ? Test with Swagger endpoint
6. ? Verify email received

---

## Quick Checklist

- [ ] Email section added to appsettings.json
- [ ] DefaultFromAddress set
- [ ] SMTP Host correct
- [ ] SMTP Port correct (usually 587)
- [ ] Username correct
- [ ] Password/API key correct
- [ ] EnableSsl set correctly (true for 587)
- [ ] Application restarted
- [ ] Test email sent and received

---

**After adding this config and restarting, emails should be sent automatically when reports are generated!** ???
