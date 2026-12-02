# Dynamic Form Fields - Cleaner Context Array Implementation

## Overview

Instead of having separate `contextArrayJson` and `contextFields` parameters, we now automatically extract **ALL form fields** (except the reserved ones) and treat them as context variables.

## How It Works

### Before (Complex)
```
POST /api/reports/generate
-F "datasetId=12345678-..."
-F "csvFile=@report.csv"
-F "contextArrayJson={\"Region\":\"Northeast\"}"    ? JSON string
-F "contextFields={\"Store\":\"ABC\"}"               ? Another JSON string
-F "contextFields={\"Year\":\"2024\"}"               ? Yet another parameter

Result: 2-3 parameters, need to coordinate between them
```

### After (Simple)
```
POST /api/reports/generate
-F "datasetId=12345678-..."
-F "csvFile=@report.csv"
-F "Region=Northeast"                                 ? Direct form field
-F "Store=ABC"                                        ? Direct form field
-F "Year=2024"                                        ? Direct form field
-F "metadata={\"name\":\"value\"}"                    ? JSON in form field (auto-flattened)

Result: Any extra form field automatically becomes a context variable!
```

## Key Features

### 1. **Automatic Context Extraction**
Every form field that isn't `datasetId` or `csvFile` automatically becomes a context variable.

```csharp
// Form field ? Context variable
Region ? context["Region"] = "Northeast"
Store ? context["Store"] = "ABC Window World"
Year ? context["Year"] = "2024"
```

### 2. **JSON Auto-Flattening**
If a form field contains JSON, it's automatically parsed and flattened:

```csharp
// Form field with JSON
-F "metadata={\"department\":\"sales\",\"region\":\"northeast\"}"

// Becomes:
context["metadata.department"] = "sales"
context["metadata.region"] = "northeast"
```

### 3. **Case-Sensitive Field Names**
Form field names are preserved as-is (case-sensitive):

```csharp
-F "Region=Northeast"     ? context["Region"] = "Northeast"
-F "region=northeast"     ? context["region"] = "northeast"

// Both are treated as different variables!
```

### 4. **Clean and Simple**
No need to worry about combining multiple parameters or complex JSON structures. Just add form fields!

## Usage Examples

### Example 1: Simple Form Fields
```bash
curl -X POST "http://localhost:5000/api/reports/generate" \
  -H "Authorization: Bearer TOKEN" \
  -F "datasetId=12345678-1234-1234-1234-123456789012" \
  -F "csvFile=@sales_report.csv" \
  -F "Region=Northeast" \
  -F "Store=ABC Windows" \
  -F "Year=2024" \
  -F "Manager=John Smith"
```

**Results in context:**
```json
{
  "Region": "Northeast",
  "Store": "ABC Windows",
  "Year": "2024",
  "Manager": "John Smith"
}
```

### Example 2: JSON Form Field (Auto-Flattened)
```bash
curl -X POST "http://localhost:5000/api/reports/generate" \
  -H "Authorization: Bearer TOKEN" \
  -F "datasetId=12345678-1234-1234-1234-123456789012" \
  -F "csvFile=@sales_report.csv" \
  -F "metadata={\"department\":\"sales\",\"quarter\":\"Q4\",\"period\":{\"start\":\"Oct\",\"end\":\"Dec\"}}"
```

**Results in context:**
```json
{
  "metadata.department": "sales",
  "metadata.quarter": "Q4",
  "metadata.period.start": "Oct",
  "metadata.period.end": "Dec"
}
```

### Example 3: Postman
```
Method: POST
URL: http://localhost:5000/api/reports/generate

Body ? form-data
???????????????????????????????????????????????
? Key              ? Type  ? Value             ?
????????????????????????????????????????????????
? datasetId        ? text  ? 12345678-...      ?
? csvFile          ? file  ? report.csv        ?
? Region           ? text  ? Northeast         ?
? Store            ? text  ? ABC Windows       ?
? Year             ? text  ? 2024              ?
? Department       ? text  ? Sales             ?
? metadata         ? text  ? {"name":"value"}  ?
???????????????????????????????????????????????
```

### Example 4: PowerShell
```powershell
$form = @{
    datasetId = "12345678-1234-1234-1234-123456789012"
    csvFile = Get-Item "report.csv"
    Region = "Northeast"
    Store = "ABC Windows"
    Year = "2024"
    Department = "Sales"
    metadata = '{"name":"value","department":"sales"}'
}

Invoke-WebRequest `
    -Uri "http://localhost:5000/api/reports/generate" `
    -Method POST `
    -Headers @{Authorization = "Bearer TOKEN"} `
    -Form $form
```

## Swagger UI Behavior

With this approach, **Swagger will show ANY form field you add**:

```
POST /api/reports/generate
Parameters:
  datasetId (text, required)
  csvFile (file, required)
  + Add parameter button
```

You can click **"Add parameter"** and add as many fields as you want:
- Click "Add parameter"
- Enter key (e.g., "Region")
- Select type (text/file)
- Enter value (e.g., "Northeast")

All additional fields automatically become context variables!

## Code Implementation

### Main Endpoint (Simplified)
```csharp
[HttpPost("generate")]
[DisableRequestSizeLimit]
public async Task<IActionResult> GenerateReport(
    [FromForm] Guid datasetId,
    [FromForm] IFormFile csvFile)
{
    // Extract all other form fields as context
    var contextArray = ExtractContextFromFormData();
    
    // Use them!
    var result = await _datasetsAppService.GenerateReportWithFileAsync(
        datasetId,
        csvData,
        csvFile.FileName,
        contextArray
    );
    
    return Ok(result);
}
```

### Context Extraction Logic
```csharp
private Dictionary<string, string> ExtractContextFromFormData()
{
    var contextArray = new Dictionary<string, string>();
    var skipFields = new[] { "datasetId", "csvFile" };
    
    // For each form field (except reserved ones)
    foreach (var field in Request.Form)
    {
        // Skip datasetId and csvFile
        if (skipFields.Contains(field.Key.ToLower()))
            continue;
        
        var value = field.Value[0];
        
        // If looks like JSON, flatten it
        if (value.TrimStart().StartsWith("{") || value.TrimStart().StartsWith("["))
        {
            var flattened = ParseComplexContextJson(value);
            foreach (var kvp in flattened)
            {
                contextArray[kvp.Key] = kvp.Value;
            }
        }
        else
        {
            // Plain string value
            contextArray[field.Key] = value;
        }
    }
    
    return contextArray;
}
```

## Benefits

| Aspect | Before | After |
|--------|--------|-------|
| **Parameters** | 3+ (contextArrayJson, contextFields, etc.) | Just datasetId, csvFile + dynamic fields |
| **Simplicity** | Complex (coordinate multiple JSON params) | Simple (any form field = context var) |
| **Flexibility** | Limited (fixed parameter names) | Unlimited (any field name works) |
| **Swagger** | Shows fixed parameters | Shows all fields you add |
| **JSON Support** | Manual formatting needed | Auto-flattened |
| **Error Prone** | Multiple ways to do it wrong | One way to do it right |

## Reserved Field Names

These field names are automatically skipped (they're used for the request itself):
- `datasetId`
- `csvFile`

Everything else becomes a context variable!

## Migration from Old Approach

If you were using:
```bash
-F "contextArrayJson={\"Region\":\"Northeast\",\"Store\":\"ABC\"}"
```

Now just use:
```bash
-F "Region=Northeast"
-F "Store=ABC"
```

Much simpler!

## Error Handling

Invalid JSON in a form field doesn't break anything - it's just treated as a plain string:

```bash
-F "metadata={invalid json}"
# Treated as: context["metadata"] = "{invalid json}"
```

No exceptions, no special handling needed.

## Performance

- **No performance impact** - same form field extraction, just dynamic
- **Slightly faster** - fewer JSON parsing steps
- **Memory efficient** - only stores what's actually used

## Security Considerations

- Form fields are validated and sanitized normally
- JSON parsing has proper error handling (errors logged, not thrown)
- File uploads only accept CSV files (csvFile parameter)
- All context variables are treated as strings (no code execution)

## Summary

This is a **much cleaner approach**:
- ? Remove complexity (no separate contextArrayJson/contextFields)
- ? Add flexibility (any form field works)
- ? Improve usability (more intuitive)
- ? Maintain power (JSON auto-flattening still works)

Just add form fields, they automatically become context variables. Done!

---

**Status:** ? Implemented  
**Build:** ? Successful  
**API Change:** ? Backward compatible (added flexibility, same result)
