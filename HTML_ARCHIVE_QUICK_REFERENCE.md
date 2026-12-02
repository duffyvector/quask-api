# ??? Quick Reference: HTML Archive Structure

## What Changed

**Reports now archive HTML documents in Blob Storage with organized folder structure**

### Old Structure (? Flat)
```
Container: reports
  - SalesReport_20250624_143022.html
  - SalesReport_20250624_143523.html
  - QuarterlyAnalysis_20250624_144001.html
```

### New Structure (? Organized)
```
Container: aireports
  /aireports/
    F001/                           ? Franchise Number
      SalesReport/                  ? Report Name
        2025/                       ? Year
          06/                       ? Month
            SalesReport-F001-2025-06.html   ? Filename
```

---

## Folder Path Format

```
/aireports/{franchiseNumber}/{reportName}/{year}/{month}/{filename}

Components:
  franchiseNumber = Context variable (e.g., F001, F002, MASTER)
  reportName = Dataset.ReportFilename (e.g., SalesReport)
  year = Current UTC year (e.g., 2025)
  month = Current UTC month (e.g., 06 for June)
```

---

## Filename Format

```
{reportName}-{franchiseNumber}-{year}-{month}.html

Examples:
  SalesReport-F001-2025-06.html
  QuarterlyAnalysis-F002-2025-06.html
  CustomerAnalysis-MASTER-2025-01.html
```

---

## Required Context

### In Your API Call

```json
{
  "franchiseNumber": "F001",
  "reportName": "SalesReport",
  "year": "2025",
  "month": "06"
}
```

### If Missing

- **franchiseNumber** ? Falls back to `"default"`
- **reportName** ? Uses `dataset.ReportFilename` or `"Report"`
- **year/month** ? Uses current UTC date

---

## Example Paths

### Single Franchise, Multiple Reports
```
/aireports/F001/
  ??? SalesReport/2025/06/SalesReport-F001-2025-06.html
  ??? SalesReport/2025/07/SalesReport-F001-2025-07.html
  ??? QuarterlyAnalysis/2025/Q2/QuarterlyAnalysis-F001-2025-Q2.html
  ??? CustomerAnalysis/2025/06/CustomerAnalysis-F001-2025-06.html
```

### Multiple Franchises, Same Report
```
/aireports/
  ??? F001/SalesReport/2025/06/SalesReport-F001-2025-06.html
  ??? F002/SalesReport/2025/06/SalesReport-F002-2025-06.html
  ??? F003/SalesReport/2025/06/SalesReport-F003-2025-06.html
  ??? MASTER/SalesReport/2025/06/SalesReport-MASTER-2025-06.html
```

---

## Email Integration

Email now includes HTML archive link:

```html
Download Report:
?????????????????????????????????????????????
?   ?? Download PDF   ?  ?? View HTML       ?
?  (formatted)        ?  (archived)         ?
?  PDF link (7 days)  ?  HTML link (7 days) ?
?????????????????????????????????????????????

Both links expire in 7 days
HTML archived at: /aireports/F001/SalesReport/2025/06/
```

---

## API Usage

### JavaScript
```javascript
const response = await fetch('/api/reports/generate', {
  method: 'POST',
  body: formData,
  headers: { 'Authorization': 'Bearer ' + token }
});

// formData includes:
// - datasetId: "your-guid"
// - csvFile: file
// - contextArrayJson: '{"franchiseNumber":"F001","reportName":"SalesReport","year":"2025","month":"06"}'
```

### cURL
```bash
curl -X POST http://localhost:21021/api/reports/generate \
  -H "Authorization: Bearer {token}" \
  -F "datasetId=550e8400-e29b-41d4-a716-446655440000" \
  -F "csvFile=@report.csv" \
  -F "contextArrayJson={\"franchiseNumber\":\"F001\",\"reportName\":\"SalesReport\",\"year\":\"2025\",\"month\":\"06\"}"
```

---

## Accessing Archives

### Azure Portal
1. Storage Account ? aireports container
2. Navigate by folders:
   - F001 ? SalesReport ? 2025 ? 06
3. Click HTML file to download or view

### Azure CLI
```bash
# List all reports for F001
az storage blob list \
  --container-name aireports \
  --prefix "aireports/F001/" \
  --account-name youraccount

# Download specific report
az storage blob download \
  --container-name aireports \
  --name "aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html" \
  --file ./report.html \
  --account-name youraccount
```

---

## Compliance & Queries

### Find Reports By
- **Franchise**: `/aireports/F001/`
- **Report Type**: `/aireports/*/SalesReport/`
- **Year**: `/aireports/*/*/2025/`
- **Month**: `/aireports/*/*/*/2025/06/`
- **Specific**: `/aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html`

### Audit Trail
? Timestamp (year/month in path)
? Franchise (in path)
? Report Type (in path)
? Content (viewable HTML)
? Access (SAS token logs)

---

## Configuration

### Dataset Settings
```
AgentType: "Report"
ReportFilename: "SalesReport"  ? Used in folder/filename
EmailCC: "recipient@example.com"
AIModel: (optional) "claude-haiku-4-5-20251001"
```

### Context Variables (Required)
```
{
  "franchiseNumber": "F001",      ? Use your franchise codes
  "reportName": "SalesReport"     ? Use meaningful names
}
```

### Azure Configuration (appsettings.json)
```json
"AzureBlob": {
  "AccountName": "youraccount",
  "AccountKey": "your-key",
  "ConnectionString": "DefaultEndpointsProtocol=https;..."
}
```

---

## Logging Output

When report is generated:

```
INFO: Archive path: aireports/F001/SalesReport/2025/06
INFO: Filename: SalesReport-F001-2025-06.html
INFO: HTML blob uploaded successfully to archive: 
      aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html
INFO: Archive structure: 
      /aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html
```

---

## Build Status

? **Build Successful** - No errors

---

## Next Steps

1. **Restart app**: `dotnet run`
2. **Generate test report** with Swagger
3. **Verify in Azure Portal**: aireports container
4. **Check email**: HTML link included

---

**Your reports are now professionally archived!** ??
