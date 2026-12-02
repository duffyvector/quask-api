# ?? Quick Setup: Add Email Config to Your appsettings.json

## Where to Add It

Open: `src/vectorapp.Web.Host/appsettings.json`

**Find this line:**
```json
  "AI": {
    "Anthropic": {
```

**Add this BEFORE it:**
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

---

## Gmail Setup (60 Seconds)

### 1. Go to Google Account
https://myaccount.google.com ? Security

### 2. Enable 2-Factor Auth
(If not already enabled)

### 3. Create App Password
- Go to "App passwords"
- Select "Mail" and "Windows Computer"
- Google generates 16 characters
- **Copy it**

### 4. Paste in appsettings.json
```json
"Password": "xxxx xxxx xxxx xxxx"  ? Your 16-char password
```

### 5. Replace Email Address
```json
"DefaultFromAddress": "your-actual-email@gmail.com"
"UserName": "your-actual-email@gmail.com"
```

### 6. Restart App
```bash
dotnet run
```

### 7. Test
- Go to Swagger
- POST /api/reports/generate
- Check email inbox

---

## Your Config Template

Just fill in the blanks:

```json
"Email": {
  "DefaultFromAddress": "___your-email@gmail.com___",
  "DefaultFromDisplayName": "Report Generator",
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "UserName": "___your-email@gmail.com___",
    "Password": "___your-16-char-app-password___",
    "Domain": "",
    "EnableSsl": true,
    "UseDefaultCredentials": false
  }
}
```

---

## Other Email Providers

### Office 365
```json
"Email": {
  "DefaultFromAddress": "your@company.com",
  "DefaultFromDisplayName": "Report Generator",
  "Smtp": {
    "Host": "smtp.office365.com",
    "Port": 587,
    "UserName": "your@company.com",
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
    "Password": "SG.your-sendgrid-api-key",
    "Domain": "",
    "EnableSsl": true,
    "UseDefaultCredentials": false
  }
}
```

---

## Verify in Logs

After restarting, when you generate a report, you should see:
```
INFO: Sending email to company@example.com
INFO: Report sent successfully
```

---

**That's it! Emails will now be sent.** ??
