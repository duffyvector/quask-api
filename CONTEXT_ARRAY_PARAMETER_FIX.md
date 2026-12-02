# Context Array Parameter - Reports Endpoint Update

## Issue Fixed

The `contextArrayJson` parameter was missing from the `/api/reports/generate` endpoint. This is critical for passing context variables (like Region, Store, ReportDate, etc.) to the report generation system.

## What Changed

Added explicit support for `contextArrayJson` parameter to the `GenerateReport` endpoint:

```csharp
public async Task<IActionResult> GenerateReport(
    [FromForm] Guid datasetId,
    IFormFile csvFile,
    [FromForm] string contextArrayJson = null)  // ? NEW PARAMETER
```

## How to Use

### Method 1: JSON Parameter (Recommended for complex data)

```javascript
const formData = new FormData();
formData.append('datasetId', '550e8400-e29b-41d4-a716-446655440000');
formData.append('csvFile', csvFileInput.files[0]);
formData.append('contextArrayJson', JSON.stringify({
  "Region": "Northeast",
  "Store": "Window World of the Carolinas",
  "Year": "2024",
  "ReportDate": "2026-06-23"
}));

fetch('/api/reports/generate', {
  method: 'POST',
  body: formData
});
```

### Method 2: Individual Form Fields

```javascript
const formData = new FormData();
formData.append('datasetId', '550e8400-e29b-41d4-a716-446655440000');
formData.append('csvFile', csvFileInput.files[0]);
formData.append('Region', 'Northeast');
formData.append('Store', 'Window World of the Carolinas');
formData.append('Year', '2024');

fetch('/api/reports/generate', {
  method: 'POST',
  body: formData
});
```

### Method 3: Combined (Both contextArrayJson + form fields)

```javascript
const formData = new FormData();
formData.append('datasetId', '550e8400-e29b-41d4-a716-446655440000');
formData.append('csvFile', csvFileInput.files[0]);
// JSON parameter
formData.append('contextArrayJson', JSON.stringify({
  "Region": "Northeast",
  "Store": "Window World of the Carolinas"
}));
// Additional form fields (override contextArrayJson if same key)
formData.append('Year', '2024');

fetch('/api/reports/generate', {
  method: 'POST',
  body: formData
});
```

## Context Variables

The endpoint automatically adds:
- **GeneratedDate**: Current date and time (format: `yyyy-MM-dd HH:mm:ss`)

You can pass any custom variables that will be available for:
1. **System Prompt Substitution**: {{Region}}, {{Store}}, {{Year}}, etc.
2. **Header/Footer Variables**: {{Region}}, {{Store}}, {{ReportDate}}
3. **Email Subject/Body**: {{Region}}, {{Store}}, {{Year}}
4. **Report Filename**: {{Region}}_Report_{{Year}}.pdf

## Extraction Priority

When the same variable exists in both contextArrayJson and form fields:
1. **contextArrayJson** values are loaded first
2. **Form field** values override contextArrayJson (if same key)
3. **GeneratedDate** is auto-added if not present

## API Documentation (Updated)

```
POST /api/reports/generate
Content-Type: multipart/form-data

Parameters:
- datasetId (required): GUID of the Report agent dataset
- csvFile (required): CSV file to process
- contextArrayJson (optional): JSON string with context variables
  Example: {"Region":"Northeast","Year":"2024"}

Additional form fields (optional):
- Any other form fields are treated as context variables
- Example: Region=Northeast, Year=2024

Response:
{
  "success": true,
  "message": "Report generation started...",
  "jobId": "550e8400-e29b-41d4-a716-446655440000"
}
```

## Files Modified

- `src\vectorapp.Web.Host\Controllers\ReportsController.cs`
  - Added `contextArrayJson` parameter to `GenerateReport()` method
  - Updated `ExtractContextFromFormData()` to accept and parse contextArrayJson
  - Improved logging for context variable extraction
  - Updated documentation and examples

## Benefits

? Explicit parameter for JSON context data  
? Support for individual form fields as context variables  
? Backward compatible (parameter is optional)  
? Flexible - use JSON, form fields, or both  
? Proper logging for debugging  
? Auto-generated variables (GeneratedDate)  

## Testing

1. **Test with contextArrayJson only:**
   ```
   contextArrayJson={"Region":"Northeast","Year":"2024"}
   ```

2. **Test with form fields only:**
   ```
   Region=Northeast
   Year=2024
   ```

3. **Test with combined:**
   ```
   contextArrayJson={"Region":"Northeast"}
   Year=2024
   ```

4. **Verify variables are available in:**
   - Report system prompt
   - Header/footer
   - Email subject/body
   - Report filename
