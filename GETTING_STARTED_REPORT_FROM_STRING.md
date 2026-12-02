# Getting Started with Report Generation from String API

## ?? Quick Start (5 minutes)

### Step 1: Get Your DatasetId

Find a Dataset configured for Report generation:
- Navigate to Datasets page
- Find a "Report Agent" dataset
- Copy its ID (GUID)

### Step 2: Make Your First Request

Use this basic request (replace with your values):

```bash
curl -X POST http://localhost:21021/api/reports/generate-from-string \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <REDACTED>" \
  -d '{
    "datasetId": "YOUR_DATASET_ID",
    "csvContent": "Name,Amount\nJohn,1000\nJane,2000",
    "toEmails": "recipient@company.com"
  }'
```

### Step 3: Check the Response

```json
{
  "success": true,
  "message": "Report generation started. You will receive the report via email shortly.",
  "jobId": "550e8400-e29b-41d4-a716-446655440000"
}
```

? If you see this, your report is being generated!

---

## ?? What You Need to Know

### The Endpoint
```
POST /api/reports/generate-from-string
```

### Required Fields
1. **datasetId** - Your Report dataset ID (GUID format)
2. **csvContent** - CSV data as string (use `\n` for new lines)
3. **toEmails** - At least one email address (optional, but needed for delivery)

### Optional Fields
- **contextArray** - Template variables as object
- **ccEmails** - Carbon copy recipients
- **bccEmails** - Blind carbon copy recipients
- **addToMailchimp** - Add recipients to mailing list

---

## ?? Common Examples

### Example 1: Simple Sales Report
```json
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "csvContent": "Product,Q1,Q2,Q3,Q4\nWidget,100,120,140,160\nGadget,50,55,60,65",
  "toEmails": "sales@company.com"
}
```

### Example 2: Report with Context Variables
```json
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "csvContent": "Department,Revenue\nSales,100000\nMarketing,50000",
  "contextArray": {
    "Year": "2024",
    "Quarter": "Q1"
  },
  "toEmails": "exec@company.com"
}
```

### Example 3: Multi-Recipient Report
```json
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "csvContent": "Date,Event,Count\n2024-01-01,Login,1000\n2024-01-02,Login,1200",
  "toEmails": "team1@company.com;team2@company.com",
  "ccEmails": "manager@company.com"
}
```

---

## ?? Testing in Your Browser Console

```javascript
const request = {
  datasetId: "550e8400-e29b-41d4-a716-446655440000",
  csvContent: "Name,Amount\nJohn,1000\nJane,2000",
  toEmails: "user@company.com"
};

fetch('/api/reports/generate-from-string', {
  method: 'POST',
  headers: {
    'Content-Type': 'application/json',
    'Authorization': `Bearer ${localStorage.getItem('token')}`
  },
  body: JSON.stringify(request)
})
.then(r => r.json())
.then(data => {
  console.log('Job ID:', data.jobId);
  console.log('Status:', data.success ? '? Success' : '? Failed');
  console.log('Message:', data.message);
});
```

---

## ?? Configuration Notes

### CSV Format
- First row should be headers
- Use newline character (`\n`) between rows
- No special encoding needed (UTF-8 by default)

### Email Recipients
- Separate multiple emails with semicolons: `"a@x.com;b@x.com"`
- Or commas: `"a@x.com,b@x.com"`
- Spaces are OK: `"a@x.com; b@x.com"`

### Context Variables
- Use as template placeholders in your report template
- Format: `{"Key1": "Value1", "Key2": "Value2"}`
- `GeneratedDate` is auto-added if missing

---

## ?? Troubleshooting

### Problem: "DatasetId is required"
**Solution**: Check that datasetId is provided and not empty

### Problem: "CSV content is required"  
**Solution**: Check that csvContent is provided and not empty

### Problem: 401 Unauthorized
**Solution**: 
1. Check authorization token is valid
2. Verify user has `Pages_Datasets` permission
3. Check Authorization header format: `Authorization: Bearer <REDACTED>`

### Problem: Report not received by email
**Solution**:
1. Check email addresses are correct
2. Verify SMTP is configured
3. Check email log for delivery errors
4. Verify recipient email is not on blocklist

### Problem: Large CSV causes timeout
**Solution**: 
1. Break into smaller reports
2. Request body size limit is ~100MB typically
3. Consider batch processing

---

## ?? Full Documentation

For detailed information, see:
- ?? **REPORT_GENERATION_FROM_STRING_API.md** - Complete reference
- ?? **REPORT_FROM_STRING_QUICK_REF.md** - Quick reference guide
- ?? **TESTING_GUIDE_REPORT_FROM_STRING.md** - Testing with cURL, PowerShell, Postman

---

## ?? Use Cases

| Use Case | Why This Endpoint |
|----------|------------------|
| **Database Report** | Query DB, convert to CSV string, send report |
| **API Integration** | Fetch data from API, generate report |
| **Calculated Data** | Compute report data, generate report |
| **Batch Processing** | Process multiple records, generate report |
| **Third-party Data** | Receive data, generate report |

---

## ?? Comparison with File Upload

| Aspect | String Input (New) | File Upload (Original) |
|--------|-------------------|----------------------|
| **When to Use** | API/Programmatic | Browser/User Upload |
| **Input Type** | JSON string | Multipart file |
| **Complexity** | Lower | Higher |
| **Best For** | Backend services | Frontend applications |

---

## ? Next Steps

1. **Test It** - Use the examples above
2. **Integrate It** - Add to your application
3. **Monitor It** - Check logs for processing
4. **Scale It** - Handle multiple reports as needed

---

## ?? Pro Tips

### Tip 1: CSV Generation
```javascript
// Generate CSV from array of objects
const data = [{name: 'John', amount: 1000}, {name: 'Jane', amount: 2000}];
const headers = Object.keys(data[0]).join(',');
const rows = data.map(obj => Object.values(obj).join(',')).join('\n');
const csv = headers + '\n' + rows;
```

### Tip 2: Template Variables
```json
{
  "contextArray": {
    "Year": new Date().getFullYear().toString(),
    "Month": new Date().toLocaleString('default', { month: 'long' }),
    "Day": new Date().getDate().toString()
  }
}
```

### Tip 3: Batch Processing
```javascript
// Send multiple reports
const datasets = ['id1', 'id2', 'id3'];
for (const id of datasets) {
  await fetch('/api/reports/generate-from-string', {
    method: 'POST',
    body: JSON.stringify({
      datasetId: id,
      csvContent: generateCsv(),
      toEmails: 'recipient@company.com'
    })
  });
}
```

---

## ?? Security Notes

- ? Authorization required (`Pages_Datasets` permission)
- ? User context is enforced
- ? Input validation performed
- ? Email addresses validated
- ? Log entries created for audit trail

---

## ?? Need Help?

1. Check the comprehensive guide: `REPORT_GENERATION_FROM_STRING_API.md`
2. Review testing examples: `TESTING_GUIDE_REPORT_FROM_STRING.md`
3. Check application logs for error details
4. Verify dataset configuration

---

## ?? You're Ready!

Your new endpoint is ready to use. Start with the examples above and integrate into your application.

**Happy reporting! ??**
