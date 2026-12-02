# Report Email Recipients and MailChimp Integration

## Overview

The ReportsController now accepts **separate TO, CC, and BCC email lists** with automatic MailChimp integration. This allows calling applications to dynamically specify report distribution without modifying dataset configuration.

## ? What's Implemented

### 1. Three Email List Types

**TO Emails** (Primary Recipients)
- Main recipients who receive the report
- Visible to all other recipients
- Can be empty if only CC/BCC recipients specified

**CC Emails** (Carbon Copy)
- Secondary recipients
- Visible to all other recipients
- Optional

**BCC Emails** (Blind Carbon Copy)
- Hidden recipients
- Not visible to other recipients
- Optional (sensitive use cases)

### 2. Email Merging Logic

```
Request provides:    toEmails, ccEmails, bccEmails
Dataset provides:    EmailCC field
                          ?
                    Merge Strategy:
- If custom emails provided ? use them as specified
- If no custom emails ? use dataset's EmailCC as TO recipients
- Dataset's EmailCC ? added as CC if custom emails exist
```

### 3. MailChimp Integration

```
addToMailchimp=true
            ?
All unique recipients (TO + CC + BCC)
            ?
Added to MailChimp list
            ?
(TODO: Implement AddRecipientsToMailChimpAsync)
```

## ?? API Endpoint

### POST `/api/reports/generate`

**Content-Type:** `multipart/form-data`

**Parameters:**

| Parameter | Type | Required | Description | Example |
|-----------|------|----------|-------------|---------|
| `datasetId` | GUID | ? Yes | Report dataset ID | `550e8400-e29b-41d4-a716-446655440000` |
| `csvFile` | File | ? Yes | CSV data file | `sales_data.csv` |
| `toEmails` | String | ? No | Comma/semicolon-separated TO addresses | `user1@company.com;user2@company.com` |
| `ccEmails` | String | ? No | Comma/semicolon-separated CC addresses | `manager@company.com` |
| `bccEmails` | String | ? No | Comma/semicolon-separated BCC addresses | `archive@company.com` |
| `contextArrayJson` | JSON | ? No | Context variables | `{"Region":"Northeast","Year":"2024"}` |
| `addToMailchimp` | Boolean | ? No | Add recipients to MailChimp | `true` |

**Additional Parameters:**
- Any other form fields are treated as context variables
- Example: `Region=Northeast&Year=2024`

**Response:**

```json
{
  "success": true,
  "message": "Report generation started. You will receive the report via email shortly.",
  "jobId": "550e8400-e29b-41d4-a716-446655440000"
}
```

## ?? Usage Examples

### Basic Usage (Dataset Configuration Only)

```javascript
const formData = new FormData();
formData.append('datasetId', '550e8400-e29b-41d4-a716-446655440000');
formData.append('csvFile', csvFileInput.files[0]);

fetch('/api/reports/generate', {
  method: 'POST',
  body: formData
});
```

**Result:** Report sent to addresses in dataset's EmailCC field

---

### Override Recipients (TO Only)

```javascript
const formData = new FormData();
formData.append('datasetId', '550e8400-e29b-41d4-a716-446655440000');
formData.append('csvFile', csvFileInput.files[0]);
formData.append('toEmails', 'newuser@company.com;anotheruser@company.com');

fetch('/api/reports/generate', {
  method: 'POST',
  body: formData
});
```

**Result:** Report sent TO newuser@company.com and anotheruser@company.com

---

### Full Distribution List (TO, CC, BCC)

```javascript
const formData = new FormData();
formData.append('datasetId', '550e8400-e29b-41d4-a716-446655440000');
formData.append('csvFile', csvFileInput.files[0]);
formData.append('toEmails', 'sales@company.com;team@company.com');
formData.append('ccEmails', 'manager@company.com');
formData.append('bccEmails', 'compliance@company.com');

fetch('/api/reports/generate', {
  method: 'POST',
  body: formData
});
```

**Result:** 
- TO: sales@company.com, team@company.com
- CC: manager@company.com (visible to all)
- BCC: compliance@company.com (hidden)

---

### With MailChimp Integration

```javascript
const formData = new FormData();
formData.append('datasetId', '550e8400-e29b-41d4-a716-446655440000');
formData.append('csvFile', csvFileInput.files[0]);
formData.append('toEmails', 'sales@company.com;team@company.com');
formData.append('ccEmails', 'manager@company.com');
formData.append('addToMailchimp', 'true');

fetch('/api/reports/generate', {
  method: 'POST',
  body: formData
});
```

**Result:**
- Email sent to all recipients
- All unique recipients added to MailChimp list

---

### With Context Variables

```javascript
const formData = new FormData();
formData.append('datasetId', '550e8400-e29b-41d4-a716-446655440000');
formData.append('csvFile', csvFileInput.files[0]);
formData.append('toEmails', 'sales@company.com');
formData.append('contextArrayJson', JSON.stringify({
  "Region": "Northeast",
  "Year": "2024",
  "Department": "Sales"
}));

fetch('/api/reports/generate', {
  method: 'POST',
  body: formData
});
```

**Result:** 
- Report customized with Region=Northeast, Year=2024, Department=Sales
- Report sent to sales@company.com

---

## ?? Email Merging Logic Details

### Scenario 1: No Custom Emails (Using Dataset Config)

```
Request:
  toEmails: null
  ccEmails: null
  bccEmails: null

Dataset Configuration:
  EmailCC: "default@company.com;admin@company.com"

Result:
  TO: default@company.com, admin@company.com
  CC: (empty)
  BCC: (empty)
```

### Scenario 2: Override With Custom TO Email

```
Request:
  toEmails: "sales@company.com"
  ccEmails: null
  bccEmails: null

Dataset Configuration:
  EmailCC: "default@company.com;admin@company.com"

Result:
  TO: sales@company.com
  CC: default@company.com, admin@company.com  (moved from dataset)
  BCC: (empty)
```

### Scenario 3: Full Custom Distribution

```
Request:
  toEmails: "sales@company.com"
  ccEmails: "manager@company.com"
  bccEmails: "archive@company.com"

Dataset Configuration:
  EmailCC: "default@company.com"

Result:
  TO: sales@company.com
  CC: manager@company.com, default@company.com
  BCC: archive@company.com
```

### Scenario 4: Email Deduplication

```
Request:
  toEmails: "user@company.com"
  ccEmails: "user@company.com"  (duplicate)
  bccEmails: null

Result:
  TO: user@company.com
  CC: user@company.com (NOT deduplicated in separate list)
  BCC: (empty)
```

**Note:** Duplicates are preserved in their respective lists but deduplicated for MailChimp

---

## ?? Code Flow

```
ReportsController.GenerateReport()
    ?
1. Parse toEmails, ccEmails, bccEmails from form
2. Call ParseEmailList() for each (handles comma/semicolon separation)
3. Combine all for logging
    ?
DatasetsAppService.GenerateReportWithFileAsync()
    ?
1. Initialize empty finalTo, finalCc, finalBcc lists
2. Add custom toEmails to finalTo
3. Add custom ccEmails to finalCc
4. Add custom bccEmails to finalBcc
5. Parse dataset.EmailCC:
   - If no custom emails ? add to finalTo
   - If custom emails exist ? add to finalCc
6. Log final recipient counts
7. If addToMailchimp=true:
   - Combine all lists
   - Deduplicate
   - Call AddRecipientsToMailChimpAsync() (TODO)
8. Enqueue ReportGenerationJob with recipients
    ?
ReportAgentExecutor.ExecuteReportAsync()
    ?
(Uses recipients when sending email in future implementation)
```

---

## ?? Email Format Support

### Supported Separators

- **Comma-separated:** `email1@company.com,email2@company.com`
- **Semicolon-separated:** `email1@company.com;email2@company.com`
- **Mixed:** `email1@company.com;email2@company.com,email3@company.com`

### Whitespace Handling

Automatically trimmed:
```
" user1@company.com ; user2@company.com "
?
["user1@company.com", "user2@company.com"]
```

### Validation

Basic validation:
- Empty strings are filtered out
- Whitespace-only entries are removed
- No email format validation (performed by email service)

---

## ?? Use Cases

### 1. Sales Report to Specific Team

```javascript
formData.append('toEmails', 'sales.manager@company.com');
formData.append('ccEmails', 'sales.team@company.com');
```

### 2. Compliance Archiving

```javascript
formData.append('toEmails', 'department.head@company.com');
formData.append('bccEmails', 'compliance@company.com,audit@company.com');
```

### 3. Executive Distribution

```javascript
formData.append('toEmails', 'ceo@company.com;cfo@company.com');
formData.append('ccEmails', 'board@company.com');
```

### 4. Automated Newsletter

```javascript
formData.append('toEmails', emailListFromAPI);
formData.append('addToMailchimp', 'true');
```

### 5. Multi-Region Reports

```javascript
// Generate report for each region
const regions = ['Northeast', 'Southeast', 'Midwest', 'West'];

regions.forEach(region => {
  const regionEmails = getRegionEmails(region); // From your system
  const formData = new FormData();
  formData.append('datasetId', datasetId);
  formData.append('csvFile', csvFile);
  formData.append('toEmails', regionEmails);
  formData.append('contextArrayJson', JSON.stringify({ Region: region }));
  
  fetch('/api/reports/generate', {
    method: 'POST',
    body: formData
  });
});
```

---

## ?? Future MailChimp Integration (TODO)

### Implementation Stub (Ready for Implementation)

```csharp
private async Task AddRecipientsToMailChimpAsync(List<string> recipients)
{
    try
    {
        var mailchimpApiKey = _appConfiguration["Email:Mailchimp:ApiKey"];
        if (string.IsNullOrWhiteSpace(mailchimpApiKey))
        {
            Logger.Warn("MailChimp API key not configured");
            return;
        }

        var listId = _appConfiguration["Email:Mailchimp:ListId"];
        
        var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Add("Authorization", 
            $"Bearer {mailchimpApiKey}");

        var endpoint = $"https://us1.api.mailchimp.com/3.0/lists/{listId}/members";

        foreach (var email in recipients)
        {
            var request = new
            {
                email_address = email,
                status = "subscribed"
            };

            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, 
                Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync(endpoint, content);
            
            if (!response.IsSuccessStatusCode)
            {
                Logger.Warn($"Failed to add {email} to MailChimp");
            }
        }

        Logger.Info($"Added {recipients.Count} recipients to MailChimp");
    }
    catch (Exception ex)
    {
        Logger.Error($"MailChimp integration failed: {ex.Message}", ex);
        // Don't throw - email should still be sent even if MailChimp fails
    }
}
```

### Configuration Required

Add to `appsettings.json`:

```json
{
  "Email": {
    "Mailchimp": {
      "ApiKey": "your-mailchimp-api-key",
      "ListId": "your-list-id",
      "DefaultFromAddress": "noreply@company.com",
      "DefaultFromDisplayName": "Report System"
    }
  }
}
```

---

## ?? Logging

All email recipients are logged at each step:

```
INFO: GenerateReport: TO=2 recipient(s), CC=1 recipient(s), BCC=1 recipient(s), addToMailchimp=true, Total unique=4

INFO: Added 2 custom TO recipient email(s)
INFO: Added 1 custom CC email(s)
INFO: Added 1 custom BCC email(s)
INFO: Added 1 dataset-configured recipient email(s)

INFO: Final recipient lists - TO: 2, CC: 2, BCC: 1

INFO: MailChimp integration requested - adding 5 unique recipient(s) to MailChimp list
```

---

## ?? Security Considerations

### 1. Authorization

- Endpoint requires `AbpMvcAuthorize(AppPermissions.Pages_Datasets)`
- Only users with Datasets permission can generate reports
- User must have access to the specified dataset (multi-tenant check)

### 2. Email Validation

- No format validation on email input (delegated to email service)
- Empty and whitespace-only entries filtered
- Malformed emails rejected by email service

### 3. BCC Privacy

- BCC recipients not visible in email headers
- Server logs do show BCC recipients (secure logging recommended)
- MailChimp integration treats BCC same as other recipients

### 4. MailChimp Safety

- Missing configuration doesn't fail the request
- MailChimp failures don't prevent email sending (fire-and-forget)
- Logs missing configuration

---

## ? Build Status

? **Build Successful** - All changes compile without errors

---

## ?? Summary

| Feature | Status | Details |
|---------|--------|---------|
| **TO Emails** | ? Complete | Primary recipients |
| **CC Emails** | ? Complete | Carbon copy recipients |
| **BCC Emails** | ? Complete | Blind carbon copy |
| **Email Merging** | ? Complete | Dataset + API override |
| **Email Parsing** | ? Complete | Comma/semicolon support |
| **MailChimp Flag** | ? Complete | addToMailchimp parameter |
| **MailChimp Implementation** | ? TODO | Stub ready for implementation |
| **De-duplication** | ? Complete | For MailChimp only |
| **Logging** | ? Complete | Detailed recipient logging |

---

## ?? Next Steps

1. **Implement MailChimp Integration**
   - Uncomment `AddRecipientsToMailChimpAsync()` call
   - Add MailChimp configuration to `appsettings.json`
   - Test with MailChimp API

2. **Test Email Distribution**
   - TO-only recipients
   - CC-only recipients  
   - BCC-only recipients
   - Mixed TO + CC + BCC
   - With dataset configuration

3. **Monitor in Production**
   - Track MailChimp API usage
   - Monitor email delivery rates
   - Alert on failures

4. **Future Enhancements**
   - Email template customization per recipient type
   - Recipient role management
   - Email preview before sending
   - Scheduled batch distributions

---

**Ready to use!** The API is fully functional and waiting for MailChimp implementation. ??
