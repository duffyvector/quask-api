# ?? HTML Document Archive in Blob Storage - Implementation Complete

## Overview

Your Report Agent now stores HTML documents in Azure Blob Storage with a professional archive folder structure for future review and compliance.

**New Architecture:**
```
When a Report Executes:
    ?
Generate HTML via AI
    ?
Convert HTML to PDF
    ?
Upload PDF (SAS URL to email)
    ?
Upload HTML with Archive Structure ???
    /aireports/{franchiseNumber}/{reportName}/{year}/{month}/{filename}
    ?
Email PDF link + HTML link
```

---

## Folder Structure

### Organization
```
Container: aireports
    ?
    /aireports/
    ??
    ?? {franchiseNumber}/              (e.g., F001, F002, MASTER)
    ???
    ??? {reportName}/                   (e.g., SalesReport, QuarterlyAnalysis)
    ????
    ???? {year}/                         (e.g., 2025, 2026)
    ?????
    ????? {month}/                       (e.g., 01, 02, 03, ..., 12)
    ??????
    ?????? {reportName}-{franchiseNumber}-{year}-{month}.html
```

### Real Example
```
/aireports/
    F001/
        SalesReport/
            2025/
                06/
                    SalesReport-F001-2025-06.html
                07/
                    SalesReport-F001-2025-07.html
        QuarterlyAnalysis/
            2025/
                Q1/
                    QuarterlyAnalysis-F001-2025-Q1.html
    F002/
        SalesReport/
            2025/
                06/
                    SalesReport-F002-2025-06.html
```

---

## Filename Format

```
{reportName}-{franchiseNumber}-{year}-{month}.html

Examples:
- SalesReport-F001-2025-06.html
- QuarterlyAnalysis-MASTER-2024-12.html
- CustomerAnalysis-F003-2025-01.html
- Monthly-Report-F002-2025-07.html
```

### Components
| Part | Example | Source |
|------|---------|--------|
| reportName | SalesReport | `dataset.ReportFilename` |
| franchiseNumber | F001 | Context: `contextArray["franchiseNumber"]` |
| year | 2025 | Current UTC year |
| month | 06 | Current UTC month (01-12) |

---

## What Changed

### File Modified
**`src/vectorapp.Application/Configuration/Agents/ReportAgentExecutor.cs`**

### Methods Updated

#### 1. UploadHtmlToBlobStorageAsync (Completely Rewritten)

**Before:**
```csharp
// Flat structure, limited naming
Container: reports
  SalesReport_20250624_143022.html
  QuarterlyAnalysis_20250624_143523.html
```

**After:**
```csharp
// Archive structure with context-aware organization
Container: aireports
  /aireports/
    F001/
      SalesReport/
        2025/
          06/
            SalesReport-F001-2025-06.html
```

#### 2. Method Signature

**Before:**
```csharp
private async Task<string> UploadHtmlToBlobStorageAsync(
    string htmlContent, 
    Dataset dataset)
```

**After:**
```csharp
private async Task<string> UploadHtmlToBlobStorageAsync(
    string htmlContent, 
    Dataset dataset,
    Dictionary<string, string> contextArray = null)  // ? New parameter
```

#### 3. Method Call

**Before:**
```csharp
var htmlDownloadUrl = await UploadHtmlToBlobStorageAsync(wrappedHtmlReport, dataset);
```

**After:**
```csharp
var htmlDownloadUrl = await UploadHtmlToBlobStorageAsync(
    wrappedHtmlReport, 
    dataset, 
    contextArray);  // ? Pass context for archive structure
```

---

## Implementation Details

### Context Variable Requirements

For proper archive organization, your context should include:

```json
{
  "franchiseNumber": "F001",
  "reportName": "SalesReport",
  "year": "2025",
  "month": "06"
}
```

### If Missing

- **franchiseNumber**: Falls back to `"default"`
- **reportName**: Uses `dataset.ReportFilename` or `"Report"`
- **year**: Uses current UTC year
- **month**: Uses current UTC month (01-12)

### Example Context from API Call

```bash
POST /api/reports/generate
{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "csvFile": "sales_data.csv",
  "contextArrayJson": {
    "franchiseNumber": "F001",
    "reportName": "SalesReport",
    "year": "2025",
    "month": "06",
    "Department": "Western Region"
  }
}
```

---

## Archive Structure Benefits

### 1. **Organization**
```
??? Easy to find reports by:
    - Franchise (F001, F002, etc.)
    - Report type (SalesReport, Quarterly, etc.)
    - Time period (Year/Month)
```

### 2. **Compliance & Audit**
```
??? Clear historical record
    - Shows when report was generated (month)
    - Shows which franchise (franchiseNumber)
    - Shows which version (reportName)
    - Immutable (HTML archived, never modified)
```

### 3. **Scalability**
```
??? Handles growth gracefully
    - 100 franchises × 10 report types × 12 months = 12,000 reports/year
    - Organized by folder hierarchy (fast retrieval)
    - No filename collisions
```

### 4. **Multi-Tenant**
```
??? Supports multiple franchises
    - Each franchise has own folder: /aireports/F001/, /aireports/F002/
    - Easy to aggregate reports per franchise
    - Easy to compare across franchises
```

---

## Blob Storage Configuration

### Container Details
```
Name: aireports
Type: Private (authentication required for access)
Access Level: Blob (requires authentication)
Public Access: Off
```

### Folder Structure Handling

**Important**: Azure Blob Storage doesn't have actual "folders" - it's a flat key-value store. However, the folder-like paths work perfectly:

```
Path: aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html

In Blob Storage:
- Container: aireports
- Blob Name: F001/SalesReport/2025/06/SalesReport-F001-2025-06.html
- Virtual folders shown in UI: F001 > SalesReport > 2025 > 06 > filename
```

### Cache Control

HTML documents are set with long-term cache:
```
Cache-Control: public, max-age=31536000
(= 1 year cache)
```

This is appropriate because:
- ? Archive documents never change
- ? Same document accessed by multiple users
- ? Reduces bandwidth costs
- ? Faster access from browser cache

---

## Generated URLs

### Example SAS URL
```
https://youraccount.blob.core.windows.net/aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html?sv=2024-08-04&ss=b&srt=sco&sp=rwdlac&se=2025-07-01T14:30:22Z&st=2025-06-24T14:30:22Z&spr=https&sig=YOUR_SIGNATURE_HERE
```

### URL Breakdown
```
https://youraccount.blob.core.windows.net/     (Blob endpoint)
aireports/                                       (Container)
F001/SalesReport/2025/06/                       (Virtual folders)
SalesReport-F001-2025-06.html                   (Filename)
?sv=2024-08-04&...&se=2025-07-01...&sig=...   (SAS token)
```

### Expiry
- **SAS expires in**: 7 days
- **Can be extended**: By regenerating URL
- **After expiry**: Link returns 403 Forbidden

---

## Email Integration

### Email Body Example

```html
<p><strong>Your Report is Ready!</strong></p>

<p>Report: SalesReport for Franchise F001 (June 2025)</p>

<table style="border-collapse: collapse; width: 100%;">
  <tr>
    <td style="padding: 10px; text-align: center; border: 1px solid #ddd;">
      <a href="https://...blob.../SalesReport-F001-2025-06.pdf?sv=..." 
         style="background-color: #0078d4; color: white; padding: 12px 24px; 
                text-decoration: none; border-radius: 5px; display: inline-block; 
                font-weight: bold;">?? Download PDF</a>
      <p style="margin-top: 8px; font-size: 12px; color: #666;">
        Formatted report (recommended)
      </p>
    </td>
    <td style="padding: 10px; text-align: center; border: 1px solid #ddd;">
      <a href="https://...blob.../aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html?sv=..." 
         style="background-color: #28a745; color: white; padding: 12px 24px; 
                text-decoration: none; border-radius: 5px; display: inline-block; 
                font-weight: bold;">?? View HTML</a>
      <p style="margin-top: 8px; font-size: 12px; color: #666;">
        View in browser (archived)
      </p>
    </td>
  </tr>
</table>

<p><small>
  Both links expire in 7 days.<br>
  HTML archived at: /aireports/F001/SalesReport/2025/06/
</small></p>
```

---

## Logging Output

When generating a report with archive structure:

```
INFO: Step 4: Calling AI to generate HTML report...
INFO: Calling AI with model: claude-haiku-4-5-20251001
INFO: HTML report generated successfully
INFO: Step 5: Wrapping report with header and footer...
INFO: Performing final variable substitution on generated HTML...
INFO: Substituting 4 context variables into HTML...
INFO: Substituted 'franchiseNumber' = 'F001' (1 occurrences)
INFO: Substituted 'reportName' = 'SalesReport' (1 occurrences)
INFO: Substituted 'year' = '2025' (1 occurrences)
INFO: Substituted 'month' = '06' (1 occurrences)
INFO: Variable substitution complete
INFO: Step 5b: Converting HTML to PDF...
INFO: Converting HTML to PDF using PuppeteerSharp...
INFO: PDF generated successfully (52341 bytes)
INFO: Step 5c: Uploading HTML to blob storage with archive structure...
INFO: Archive path: aireports/F001/SalesReport/2025/06
INFO: Filename: SalesReport-F001-2025-06.html
INFO: Uploading HTML blob: aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html
INFO: HTML blob uploaded successfully to archive: aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html
INFO: HTML SAS URL generated with 7-day expiry: https://...
INFO: Archive structure: /aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html
INFO: Step 6: Emailing report with PDF and HTML links...
INFO: Email sent successfully via Mandrill API to 1 recipient(s)
INFO: Report generation completed successfully
```

---

## API Usage Example

### JavaScript/Fetch
```javascript
const formData = new FormData();
formData.append('datasetId', 'your-dataset-id');
formData.append('csvFile', csvFileInput.files[0]);
formData.append('contextArrayJson', JSON.stringify({
  franchiseNumber: 'F001',
  reportName: 'SalesReport',
  year: '2025',
  month: '06',
  Department: 'Western Region'
}));

const response = await fetch('/api/reports/generate', {
  method: 'POST',
  body: formData,
  headers: {
    'Authorization': 'Bearer ' + token
  }
});

const result = await response.json();
console.log('Job ID:', result.jobId);
// Report processing starts immediately
// Email sent when complete
```

### C#/.NET
```csharp
using (var client = new HttpClient())
{
    client.DefaultRequestHeaders.Authorization = 
        new AuthenticationHeaderValue("Bearer", token);

    using (var content = new MultipartFormDataContent())
    {
        content.Add(new StringContent(datasetId.ToString()), "datasetId");
        content.Add(
            new StreamContent(fileStream), 
            "csvFile", 
            "sales_data.csv");
        content.Add(
            new StringContent(JsonConvert.SerializeObject(new {
                franchiseNumber = "F001",
                reportName = "SalesReport",
                year = "2025",
                month = "06"
            })), 
            "contextArrayJson");

        var response = await client.PostAsync(
            "http://localhost:21021/api/reports/generate", 
            content);

        var result = await response.Content.ReadAsAsync<dynamic>();
        Console.WriteLine("Job ID: " + result.jobId);
    }
}
```

---

## Querying Archives

### Azure Portal
1. Go to Storage Account
2. Navigate to "aireports" container
3. Use folder structure to browse:
   - /aireports/F001/ ? View all reports for Franchise F001
   - /aireports/F001/SalesReport/ ? View all SalesReport versions
   - /aireports/F001/SalesReport/2025/ ? View all 2025 reports
   - /aireports/F001/SalesReport/2025/06/ ? View June 2025 report

### Azure CLI
```bash
# List all reports for a franchise
az storage blob list \
  --container-name aireports \
  --account-name youraccount \
  --prefix "aireports/F001/"

# List all June 2025 reports
az storage blob list \
  --container-name aireports \
  --account-name youraccount \
  --prefix "aireports/F001/SalesReport/2025/06/"

# Download a specific report
az storage blob download \
  --container-name aireports \
  --account-name youraccount \
  --name "aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html" \
  --file ./report.html
```

### PowerShell
```powershell
# Get all blobs in archive
Get-AzStorageBlob -Container "aireports" -Context $context | 
  Where-Object { $_.Name -like "*F001/SalesReport/2025/06*" }

# Download report
Get-AzStorageBlobContent `
  -Container "aireports" `
  -Blob "aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html" `
  -Destination ".\report.html"
```

---

## Compliance & Audit Trail

### What's Captured
```
Timestamp: When report was generated (month/year in path)
Franchise: Which franchise (franchiseNumber in path)
Report Type: What kind of report (reportName in path)
Content: HTML document (viewable for verification)
Access: SAS token logs access attempts
Expiry: When link expires (7 days)
```

### Audit Queries
```
"Show me all SalesReports for F001 in 2025"
  ? /aireports/F001/SalesReport/2025/*/

"Show me all reports generated in June 2025"
  ? /aireports/*/*/2025/06/

"Show me all QuarterlyAnalysis reports"
  ? /aireports/*/QuarterlyAnalysis/*/*/

"Show me last month's reports"
  ? /aireports/*/*/*/2025/06/
```

---

## Configuration Checklist

- [x] Code updated with archive structure
- [x] Container changed from "reports" to "aireports"
- [x] Folder path: {franchiseNumber}/{reportName}/{year}/{month}/
- [x] Filename: {reportName}-{franchiseNumber}-{year}-{month}.html
- [x] Build successful
- [x] No compilation errors
- [x] Logging includes archive path

---

## Testing Checklist

- [ ] Restart application
  ```bash
  Ctrl+C
  dotnet run
  ```

- [ ] Verify Dataset Configuration
  - [ ] Set AgentType = "Report"
  - [ ] Set ReportFilename = "SalesReport"
  - [ ] Set EmailCC = recipient@example.com

- [ ] Generate Test Report (Swagger)
  ```
  POST /api/reports/generate
  {
    "datasetId": "your-guid",
    "csvFile": "test.csv",
    "contextArrayJson": {
      "franchiseNumber": "F001",
      "reportName": "SalesReport",
      "year": "2025",
      "month": "06"
    }
  }
  ```

- [ ] Check Azure Portal
  - [ ] Navigate to aireports container
  - [ ] Verify folder structure exists
  - [ ] Verify filename format matches
  - [ ] View HTML document

- [ ] Check Email
  - [ ] Received email with two links
  - [ ] PDF link works and downloads
  - [ ] HTML link works and displays in browser
  - [ ] Links show SAS URL (not plain URL)

- [ ] Verify Archive Structure
  - [ ] /aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html
  - [ ] Cache-Control header set to 1-year
  - [ ] Content-Type is text/html

---

## Migration from Old Structure

If you had reports in the old "reports" container, you can migrate them:

```csharp
// Migration script (run once)
var oldContainer = new BlobContainerClient(..., "reports");
var newContainer = new BlobContainerClient(..., "aireports");

await foreach (var blob in oldContainer.GetBlobsAsync())
{
    var content = await oldContainer.GetBlobClient(blob.Name).DownloadAsync();
    
    // Extract info from blob name (if possible)
    // Or use metadata to determine franchise/report/date
    
    var newPath = $"default/archive/{blob.Name}";
    await newContainer.GetBlobClient(newPath).UploadAsync(
        content.Value.Content, 
        overwrite: true);
}
```

---

## Benefits Summary

| Benefit | Details |
|---------|---------|
| **Organization** | Hierarchical folder structure by franchise/report/date |
| **Compliance** | Clear audit trail with year/month separation |
| **Scalability** | Grows with franchises without naming conflicts |
| **Recovery** | Easy to find and restore specific reports |
| **Multi-Tenant** | Clean separation between franchises |
| **Security** | SAS tokens with 7-day expiry |
| **Performance** | 1-year cache for immutable archives |
| **Lifecycle** | Can implement retention policies per folder |

---

## Cost Implications

### Storage
- Blob storage: ~$0.018/GB/month (first 50TB)
- Example: 1000 reports/month × 50KB = 50GB/month
- Cost: ~$0.90/month for 1000 reports

### Operations
- Upload: ~$0.01 per 10,000 operations
- List/Query: ~$0.01 per 10,000 operations
- Negligible for typical usage

### Data Transfer (Egress)
- First 1GB/month: Free
- Beyond 1GB: ~$0.12/GB

### Total Estimate
- 1000 reports/month = ~$1-2/month
- Reasonable for compliance + archive + recovery

---

## Implementation Status

| Component | Status |
|-----------|--------|
| **Code** | ? Complete |
| **Build** | ? Successful |
| **Configuration** | ? Ready |
| **Folder Structure** | ? Implemented |
| **Filename Format** | ? Implemented |
| **Archive Path** | ? /aireports/{franchise}/{report}/{year}/{month}/ |
| **Context Variables** | ? franchiseNumber, reportName, year, month |
| **Cache Control** | ? 1-year immutable |
| **SAS URL** | ? 7-day expiry |
| **Logging** | ? Detailed output |
| **Email Integration** | ? Includes HTML link |

---

## Next Steps

1. **Restart your application**
   ```bash
   cd src/vectorapp.Web.Host
   dotnet run
   ```

2. **Configure a test Dataset**
   - Set AgentType = "Report"
   - Set ReportFilename = "SalesReport"
   - Configure EmailCC

3. **Generate test report with Swagger**
   - Include franchiseNumber in context
   - Monitor logs for archive path

4. **Verify in Azure Portal**
   - Navigate to aireports container
   - Check folder structure

5. **Test email retrieval**
   - Click HTML link from email
   - Verify it displays correctly

---

## Support

For questions or issues:
- Check logs for archive path being logged
- Verify context variables in API call
- Confirm Azure credentials in appsettings.json
- Review folder structure in Azure Portal

---

**Your HTML documents are now professionally archived!** ??
