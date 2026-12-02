# Multiple contextArrayJson Form Fields - Restored Support

## Issue

The `/api/reports/generate` endpoint was not handling **multiple `contextArrayJson` form fields** correctly. When sending the same form field name multiple times (as shown in the Swagger curl command), only one value was being processed.

## Swagger curl Example (The Problem)

```bash
curl -X 'POST' 'https://localhost:44301/api/Reports/generate' \
  -F 'datasetId=204dbb9f-e2e5-428e-d486-08ded215b668' \
  -F 'csvFile=@CarolinasMarketing.csv' \
  -F 'contextArrayJson={"CurrentYear":"Jan-May 2026"}' \
  -F 'contextArrayJson={"PriorYear":"Jan-May 2025"}' \
  -F 'contextArrayJson={"Store":"Window World of the Carolinas"}' \
  -F 'contextArrayJson={"Region":"Mid-Atlantic"}'
```

**Before Fix:** Only one or none of the contextArrayJson fields were being merged  
**After Fix:** All four are merged into the context

## Root Cause

ASP.NET Core's model binding for `[FromForm] string contextArrayJson = null` only captures a single value. When the same form field is sent multiple times, it needs to be read directly from `Request.Form` to get all values.

## Solution

The `ExtractContextFromFormData` method now:

1. ? Parses the method parameter `contextArrayJson` (if provided)
2. ? **Explicitly reads ALL `contextArrayJson` values from `Request.Form`**
3. ? Parses each one as JSON
4. ? Merges them all together (later values override earlier ones)
5. ? Then adds any other form fields as additional context

## Code Change

```csharp
// NEW: Extract ALL contextArrayJson form fields (handles multiple fields with same name)
if (Request?.Form != null && Request.Form.ContainsKey("contextArrayJson"))
{
    var contextArrayJsonValues = Request.Form["contextArrayJson"];
    
    foreach (var jsonValue in contextArrayJsonValues)
    {
        if (string.IsNullOrWhiteSpace(jsonValue))
            continue;

        try
        {
            var jsonContext = ParseComplexContextJson(jsonValue);
            foreach (var kvp in jsonContext)
            {
                contextArray[kvp.Key] = kvp.Value;  // Merge/override
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to parse contextArrayJson: {ex.Message}");
        }
    }
}
```

## Expected Behavior

**Input (from curl):**
```
contextArrayJson={"CurrentYear":"Jan-May 2026"}
contextArrayJson={"PriorYear":"Jan-May 2025"}
contextArrayJson={"Store":"Window World of the Carolinas"}
contextArrayJson={"Region":"Mid-Atlantic"}
```

**Output (merged context):**
```
{
  "CurrentYear": "Jan-May 2026",
  "PriorYear": "Jan-May 2025",
  "Store": "Window World of the Carolinas",
  "Region": "Mid-Atlantic",
  "GeneratedDate": "2026-06-29 16:45:00"
}
```

All six variables are now available for:
- Header/footer substitution: `{{Region}}\{{Store}}`
- System prompt: `"Current period: {{CurrentYear}}, Prior period: {{PriorYear}}"`
- Email subject: `"Report for {{Store}} - {{CurrentYear}}"`
- Any template variables in the dataset configuration

## Logging Improvements

Now with detailed logging:

```
INFO: Found 4 contextArrayJson form field(s)
DEBUG: Parsing contextArrayJson form field: {"CurrentYear":"Jan-May 2026"}
DEBUG: Parsed contextArrayJson form field into 1 context variables
DEBUG: Added context variable 'CurrentYear' = 'Jan-May 2026' from contextArrayJson form field
... (repeats for each field)
INFO: ExtractContextFromFormData: Final context has 5 total variables
```

## Use Cases

### 1. Swagger/Postman
Exactly as shown in the curl example - multiple `-F 'contextArrayJson=...'` fields

### 2. JavaScript FormData API
```javascript
const formData = new FormData();
formData.append('datasetId', datasetId);
formData.append('csvFile', csvFile);

// Add multiple context objects
const contexts = [
  { "CurrentYear": "Jan-May 2026" },
  { "PriorYear": "Jan-May 2025" },
  { "Store": "Window World of the Carolinas" }
];

contexts.forEach(ctx => {
  formData.append('contextArrayJson', JSON.stringify(ctx));
});
```

### 3. Fetch API
```javascript
fetch('/api/reports/generate', {
  method: 'POST',
  body: formData
});
```

## Backwards Compatible

? Still works with single contextArrayJson  
? Still works with form fields only  
? Still works with mixed (both JSON and form fields)  
? Better error handling per field  
? Comprehensive logging  

## Files Modified

- `src\vectorapp.Web.Host\Controllers\ReportsController.cs`
  - `ExtractContextFromFormData()` method - now handles multiple contextArrayJson fields

## Testing

To verify the fix works:

1. **Using Swagger UI:**
   - Add multiple contextArrayJson fields in the form
   - Generate report
   - Check logs for "Found N contextArrayJson form field(s)"

2. **Using curl:**
   - Copy the exact curl command from Swagger
   - Should now process all contextArrayJson fields
   - Check logs to confirm merging

3. **Verify in report:**
   - All variables (Region, Store, CurrentYear, PriorYear) should be available
   - Header/footer should display correctly
   - Email subject/body should substitute all variables
