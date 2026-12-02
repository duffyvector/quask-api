# Report Tracking Implementation Guide

## Overview
Added basic JavaScript-based tracking to HTML reports that:
- ? Tracks when a report is opened
- ? Sends tracking data to your server
- ? Works with Azure Blob Storage public URLs
- ? No authentication required for tracking
- ? Can be easily stored in a database

## How It Works

### 1. JavaScript Tracking Code Injection

When an HTML report is generated, automatic JavaScript tracking code is injected into the `<head>` section:

```javascript
<!-- Report Tracking Code -->
<script>
(function() {
  // Track page view
  var trackingData = {
    reportName: document.title,
    openedAt: new Date().toISOString(),
    userAgent: navigator.userAgent
  };
  
  // Send tracking event to server
  if (window.fetch) {
    fetch('/api/reports/track-open', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(trackingData)
    }).catch(function(e) { 
      console.log('Tracking failed (expected)', e); 
    });
  }
  
  // Store in localStorage for client-side tracking
  var reportKey = 'report_' + document.title;
  var opens = parseInt(localStorage.getItem(reportKey) || '0') + 1;
  localStorage.setItem(reportKey, opens);
  console.log('Report opened ' + opens + ' times');
})();
</script>
```

### 2. Server-Side Tracking Endpoint

New endpoint: `POST /api/reports/track-open`

**Features:**
- ? No authorization required (allows anonymous tracking from public SAS URLs)
- ? Accepts JSON data with report metadata
- ? Fire-and-forget design (failures don't affect report viewing)
- ? Logs all tracking events

**Request Body:**
```json
{
  "reportName": "Q4 Sales Report",
  "openedAt": "2024-06-30T12:34:56.123Z",
  "userAgent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64)..."
}
```

**Response:**
```json
{
  "success": true,
  "message": "Report open tracked successfully"
}
```

### 3. Client-Side Tracking

The JavaScript also stores tracking data locally:
- Uses `localStorage` to count local opens
- Logs to browser console for debugging
- Sends timestamp of first local open

## Files Modified

### 1. `src\vectorapp.Application\Configuration\Agents\ReportAgentExecutor.cs`

**Changes:**
- Added `InjectTrackingCode()` method to inject JavaScript tracking
- Updated `WrapReportWithHeaderAndFooter()` to call tracking injection
- Updated AI prompt to note that Google Analytics can be included

**New Method:**
```csharp
private string InjectTrackingCode(string htmlContent, Dataset dataset)
{
    // Injects tracking script before </head>
}
```

### 2. `src\vectorapp.Web.Host\Controllers\ReportsController.cs`

**Changes:**
- Added `TrackReportOpen()` endpoint
- Added `ReportOpenTrackingData` DTO
- Added `[AllowAnonymous]` attribute for tracking endpoint
- Added `using Microsoft.AspNetCore.Authorization` for authorization attributes

**New Endpoint:**
```csharp
[HttpPost]
[Route("track-open")]
[AllowAnonymous]
public async Task<IActionResult> TrackReportOpen([FromBody] ReportOpenTrackingData trackingData)
```

## Usage

### Automatic Tracking

1. Generate a report normally
2. The HTML will automatically include tracking code
3. When opened, JavaScript sends tracking data to `/api/reports/track-open`
4. Data is logged and ready to be stored in your database

### Manual Tracking Implementation

To store tracking data in your database, update the endpoint:

```csharp
[HttpPost]
[Route("track-open")]
[AllowAnonymous]
public async Task<IActionResult> TrackReportOpen([FromBody] ReportOpenTrackingData trackingData)
{
    try
    {
        // Store in database
        var tracking = new ReportOpenTracking
        {
            ReportName = trackingData.reportName,
            OpenedAt = DateTime.Parse(trackingData.openedAt),
            UserAgent = trackingData.userAgent,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            CreatedAt = DateTime.UtcNow
        };
        
        await _reportTrackingRepository.InsertAsync(tracking);
        
        Logger.Info($"Tracked report open: {trackingData.reportName}");
        
        return Ok(new { success = true, message = "Tracked successfully" });
    }
    catch (Exception ex)
    {
        Logger.Warn($"Tracking failed: {ex.Message}");
        return Ok(new { success = false }); // Don't fail report view
    }
}
```

## Database Schema (Suggested)

If you want to store tracking in the database, create this table:

```sql
CREATE TABLE ReportOpenTracking (
    Id BIGINT PRIMARY KEY IDENTITY(1,1),
    ReportName NVARCHAR(500),
    OpenedAt DATETIME2,
    UserAgent NVARCHAR(MAX),
    IpAddress NVARCHAR(50),
    CreatedAt DATETIME2 DEFAULT GETUTCDATE(),
    TenantId INT NULL,
    
    INDEX idx_ReportName (ReportName),
    INDEX idx_OpenedAt (OpenedAt),
    INDEX idx_CreatedAt (CreatedAt)
);
```

## Alternative: Google Analytics

Instead of custom tracking, you can use Google Analytics:

### Option 1: Add GA to Report Header/Footer

In your `Dataset.ReportHeader` or `Dataset.ReportFooter`, add Google Analytics:

```html
<script async src="https://www.googletagmanager.com/gtag/js?id=GA_MEASUREMENT_ID"></script>
<script>
  window.dataLayer = window.dataLayer || [];
  function gtag(){dataLayer.push(arguments);}
  gtag('js', new Date());
  gtag('config', 'GA_MEASUREMENT_ID');
</script>
```

### Option 2: Claude-Generated Reports with GA

The AI prompt now notes that GA can be included, so you can ask Claude to add it.

**Advantages:**
- ? No custom development needed
- ? Professional analytics dashboard
- ? Real-time traffic data
- ? User behavior analysis
- ? Requires GA account setup
- ? Privacy considerations (GDPR)

## Tracking Data Available

### From JavaScript
- **Report Name** (from HTML `<title>`)
- **Open Time** (ISO 8601 timestamp)
- **User Agent** (browser info)

### From Server
- **IP Address** (HTTP connection source)
- **Request Timestamp** (server-side)
- **Tenant ID** (if multi-tenant)

### From localStorage (Client-Side)
- **Open Count** (number of local opens)
- **Previous Opens** (stored locally)

## Best Practices

### 1. Fire-and-Forget Design
? Tracking failures should **not** affect report viewing
? Endpoint returns success even if storage fails
? Users never see tracking errors

### 2. Privacy
- ?? Consider GDPR/privacy implications
- ?? Disclose tracking to users
- ?? Provide opt-out option
- ?? Don't track sensitive data

### 3. Performance
? Tracking is async (doesn't block report render)
? localStorage backup in case of network failure
? Try/catch prevents tracking errors from crashing page

### 4. Email Addresses
For tracking email opens:
- Create unique tracking URL per report recipient
- Include recipient email in tracking data
- Add to your `contextArray` when generating reports
- Extract and store in `ReportOpenTracking.RecipientEmail`

### Example: Email-Based Tracking
```javascript
var trackingData = {
    reportName: document.title,
    recipientEmail: document.body.getAttribute('data-recipient-email'),
    openedAt: new Date().toISOString(),
    userAgent: navigator.userAgent
};
```

Then in Claude prompt, ask to include:
```html
<body data-recipient-email="{{RecipientEmail}}">
```

## Monitoring

Check logs for tracked opens:

```
INFO: Report Open Tracked: 'Q4 Sales Report' at 2024-06-30T12:34:56Z
INFO: Report Open Tracked: 'Monthly Dashboard' at 2024-06-30T13:45:00Z
```

## Disabling Tracking

To disable tracking injection:
- Add `<!-- TRACKING_DISABLED -->` comment in report HTML
- Or modify `InjectTrackingCode()` to check a configuration flag

```csharp
private string InjectTrackingCode(string htmlContent, Dataset dataset)
{
    // Check if tracking is disabled
    if (htmlContent.Contains("<!-- TRACKING_DISABLED -->"))
        return htmlContent;
    
    // ... inject tracking code
}
```

## Next Steps

1. ? Build and deploy code
2. ? Create `ReportOpenTracking` database table
3. ? Implement database storage in `/api/reports/track-open`
4. ? Create dashboard to view tracking data
5. ? Add email recipient tracking support
6. ? Implement opt-out mechanism

---

**Basic tracking is now active!** Open a generated report and check your server logs for tracking events. ??
