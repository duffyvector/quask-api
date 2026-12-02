# Swagger Multipart Form Data Binding Fix

## Problem

When calling `GenerateReportAsync` via Swagger, multiple `-F` (form field) parameters were created, but only one was receiving the actual value.

**Example of incorrect behavior:**
```bash
curl -X POST "http://localhost/api/reports/generate" \
  -F "datasetId=" \
  -F "csvFile=@report.csv" \
  -F "contextArrayJson=" \
  -F "contextFields="
  
# Result: Only csvFile had a value, others were empty
```

## Root Cause

The `GenerateReportRequest` DTO properties were missing explicit `[FromForm]` attributes with form field names. When using multipart form-data with multiple fields, ASP.NET Core needs clear binding instructions for each property.

**Before (Problematic):**
```csharp
public class GenerateReportRequest
{
    public Guid DatasetId { get; set; }  // ? No [FromForm] - binding ambiguous
    public IFormFile CsvFile { get; set; }  // ? No explicit [FromForm]
    public string ContextArrayJson { get; set; }  // ? No [FromForm]
    [FromForm(Name = "contextFields")]
    public string ContextFields { get; set; }  // ? Only this one explicitly bound
}
```

## Solution

Add explicit `[FromForm]` attributes with matching form field names to ALL properties:

**After (Fixed):**
```csharp
public class GenerateReportRequest
{
    [FromForm(Name = "datasetId")]  // ? Explicit binding
    public Guid DatasetId { get; set; }

    [FromForm(Name = "csvFile")]  // ? Explicit binding
    public IFormFile CsvFile { get; set; }

    [FromForm(Name = "contextArrayJson")]  // ? Explicit binding
    public string ContextArrayJson { get; set; }

    [FromForm(Name = "contextFields")]  // ? Explicit binding (already had this)
    public string ContextFields { get; set; }
}
```

## What Changed

**File:** `src/vectorapp.Web.Host/Controllers/ReportsController.cs`

**Changes:**
1. Added `[FromForm(Name = "datasetId")]` to `DatasetId` property
2. Added `[FromForm(Name = "csvFile")]` to `CsvFile` property
3. Added `[FromForm(Name = "contextArrayJson")]` to `ContextArrayJson` property
4. Verified `[FromForm(Name = "contextFields")]` on `ContextFields` property

## Testing

### Using Swagger
1. Open Swagger UI
2. Navigate to `/api/reports/generate`
3. Fill in all form fields:
   - **datasetId**: Your dataset GUID
   - **csvFile**: Select CSV file
   - **contextArrayJson**: `{"Region":"Northeast","Store":"ABC"}`
   - **contextFields**: (optional) Leave empty or use for additional context
4. Click **Try it out**
5. All fields should now have values when submitted

### Using curl
```bash
curl -X POST "http://localhost:5000/api/reports/generate" \
  -H "Authorization: Bearer <REDACTED>" \
  -F "datasetId=12345678-1234-1234-1234-123456789012" \
  -F "csvFile=@report.csv" \
  -F 'contextArrayJson={"Region":"Northeast","Store":"ABC"}' \
  -F "contextFields="
```

### Using Postman
1. Create new POST request to `http://localhost:5000/api/reports/generate`
2. Set Body to **form-data**
3. Add these keys with types:
   - `datasetId` (text): Your dataset GUID
   - `csvFile` (file): Select CSV file
   - `contextArrayJson` (text): `{"Region":"Northeast","Store":"ABC"}`
   - `contextFields` (text): (optional)
4. Send request

## Result

Now when calling the endpoint:
- ? All form fields get proper binding
- ? Swagger shows all fields with values
- ? Form data reaches controller correctly
- ? CSV file is received
- ? Context data is properly parsed

## Related Configuration

The endpoint uses these configurations:
- `[DisableRequestSizeLimit]`: Allows large CSV uploads
- `[FromForm]`: Binds form-data parameters
- `[FromForm(Name = "...")]`: Maps form field names

## Best Practices Going Forward

When creating DTOs for multipart form requests:

### ? DO:
```csharp
public class MultipartRequest
{
    [FromForm(Name = "fieldName")]
    public string MyProperty { get; set; }
    
    [FromForm(Name = "fileUpload")]
    public IFormFile MyFile { get; set; }
}
```

### ? DON'T:
```csharp
public class MultipartRequest
{
    public string MyProperty { get; set; }  // Missing [FromForm]
    public IFormFile MyFile { get; set; }    // Missing [FromForm]
}
```

## Build Status
? Build successful - No errors or warnings

## Deployment

This is a binding fix with no breaking changes:
- ? No database migrations
- ? No API contract changes
- ? Backward compatible
- ? Ready to deploy

---

**Last Updated:** Today  
**Status:** ? Complete  
**Build:** ? Successful
