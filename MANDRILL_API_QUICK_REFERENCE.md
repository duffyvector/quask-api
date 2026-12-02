# ? Quick Reference: Mandrill API Implementation

## What Changed

**Code:** Uses Mandrill API instead of SMTP  
**Config:** Added `Email:Mandrill:ApiKey`  
**Status:** ? Build successful  

---

## New Email Flow

```
Report Generated ? Upload PDF to Blob ? Send via Mandrill API ? Email with link
```

---

## Configuration

### appsettings.json

```json
"Email": {
  "DefaultFromAddress": "noreply@windowworld360.com",
  "DefaultFromDisplayName": "WW36",
  "Mandrill": {
    "ApiKey": "<REDACTED>"  ? API key added
  }
}
```

---

## Mandrill API Call

```csharp
POST https://mandrillapp.com/api/1.0/messages/send
{
  "key": "<REDACTED>",
  "message": {
    "html": "...",
    "subject": "Your Report",
    "from_email": "noreply@windowworld360.com",
    "from_name": "WW36",
    "to": [{ "email": "recipient@company.com", "type": "to" }]
  }
}
```

---

## Test It

1. **Restart app**
   ```bash
   Ctrl+C
   dotnet run
   ```

2. **Generate report in Swagger**
   - POST `/api/reports/generate`

3. **Check logs**
   ```
   INFO: Email sent successfully via Mandrill API
   ```

4. **Check email**
   - Subject: Your Report
   - Body: Message + download button
   - Link: Works!

---

## Why Mandrill API

? More reliable than SMTP  
? Better error messages  
? Email tracking built-in  
? No SMTP credential issues  
? Official Mandrill way to send  

---

## Expected Result

```
Email arrives ? Click download ? PDF downloads
                                     ?
```

---

**Ready to test!** ??
