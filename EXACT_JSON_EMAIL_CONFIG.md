# ?? Exact JSON Configuration to Add

## Current appsettings.json Structure

Your current file has this structure:

```
{
  "ConnectionStrings": {...},
  "AzureBlob": {...},
  "Dataset": {...},
  "AbpZeroLicenseCode": "...",
  "Abp": {...},
  "App": {...},
  "Authentication": {...},
  "Configuration": {...},
  "Twilio": {...},
  "Recaptcha": {...},
  "OpenIddict": {...},
  "Payment": {...},
  "HealthChecks": {...},
  "KestrelServer": {...},
  "Swagger": {...},
  "AI": {...},
  "Embedding": {...},
  "KnownEmbeddingProviders": {...},
  "Scheduling": {...},
  "PostalCodes": {...}
}
```

---

## Where to Add Email Config

Insert between **"Swagger"** and **"AI"** sections.

### BEFORE (Current)
```json
  "Swagger": {
    "ShowSummaries": false
  },
  "AI": {
    "Anthropic": {
```

### AFTER (Add Email Section)
```json
  "Swagger": {
    "ShowSummaries": false
  },
  "Email": {                    ? ADD THIS ENTIRE SECTION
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
  "AI": {
    "Anthropic": {
```

---

## Complete JSON Block to Add

Copy this exact block and replace the values:

```json
  "Email": {
    "DefaultFromAddress": "your-email@gmail.com",
    "DefaultFromDisplayName": "Report Generator",
    "Smtp": {
      "Host": "smtp.gmail.com",
      "Port": 587,
      "UserName": "your-email@gmail.com",
      "Password": "your-app-password-here",
      "Domain": "",
      "EnableSsl": true,
      "UseDefaultCredentials": false
    }
  },
```

---

## Replace These Values for Gmail

| Field | Replace With |
|-------|--------------|
| `DefaultFromAddress` | Your Gmail email address |
| `UserName` | Your Gmail email address |
| `Password` | Your 16-character Gmail app password |

**Example:**
```json
  "Email": {
    "DefaultFromAddress": "john.doe@gmail.com",
    "DefaultFromDisplayName": "Report Generator",
    "Smtp": {
      "Host": "smtp.gmail.com",
      "Port": 587,
      "UserName": "john.doe@gmail.com",
      "Password": "abcd efgh ijkl mnop",
      "Domain": "",
      "EnableSsl": true,
      "UseDefaultCredentials": false
    }
  },
```

---

## For Office 365

```json
  "Email": {
    "DefaultFromAddress": "your-email@company.com",
    "DefaultFromDisplayName": "Report Generator",
    "Smtp": {
      "Host": "smtp.office365.com",
      "Port": 587,
      "UserName": "your-email@company.com",
      "Password": "your-office365-password",
      "Domain": "",
      "EnableSsl": true,
      "UseDefaultCredentials": false
    }
  },
```

---

## For SendGrid

```json
  "Email": {
    "DefaultFromAddress": "noreply@yourcompany.com",
    "DefaultFromDisplayName": "Report Generator",
    "Smtp": {
      "Host": "smtp.sendgrid.net",
      "Port": 587,
      "UserName": "apikey",
      "Password": "SG.xxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
      "Domain": "",
      "EnableSsl": true,
      "UseDefaultCredentials": false
    }
  },
```

---

## Line-by-Line Explanation

```json
"Email": {                           // ABP looks for this section
  "DefaultFromAddress": "...",       // Email address to send FROM
  "DefaultFromDisplayName": "...",   // Name that appears in "From" field
  "Smtp": {                          // SMTP server settings
    "Host": "smtp.gmail.com",        // Gmail's SMTP server
    "Port": 587,                     // Standard TLS port
    "UserName": "...",               // Your email address
    "Password": "...",               // App password or regular password
    "Domain": "",                    // Usually empty for SMTP
    "EnableSsl": true,               // Use encryption on port 587
    "UseDefaultCredentials": false   // Use provided credentials, not Windows
  }
}
```

---

## Visual: Where It Goes in File

```json
{
  "ConnectionStrings": {
    "Default": "Server=tcp:..."
  },
  "AzureBlob": {
    ...
  },
  ...
  "Swagger": {
    "ShowSummaries": false
  },
  
  ? INSERT EMAIL SECTION HERE ?
  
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
  
  ? THIS IS WHERE IT GOES ?
  
  "AI": {
    "Anthropic": {
      "ApiKey": "..."
    },
    ...
  },
  "Embedding": {
    ...
  },
  ...
}
```

---

## After Adding

1. **Save the file**
2. **Restart your application**
   ```bash
   Ctrl+C  (to stop)
   dotnet run  (to restart)
   ```
3. **Test in Swagger**
   - POST /api/reports/generate
   - Check inbox for email

---

## Checklist

- [ ] Opened appsettings.json
- [ ] Found the "Swagger" section
- [ ] Added "Email" section after "Swagger"
- [ ] Filled in your email address
- [ ] Filled in your Gmail/Office365/SendGrid credentials
- [ ] Saved the file
- [ ] Restarted the application
- [ ] Tested the report generation endpoint
- [ ] Checked email inbox

---

**That's all you need! Just add this JSON block and restart.** ?
