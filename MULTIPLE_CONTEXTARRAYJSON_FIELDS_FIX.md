# Multiple contextArrayJson Fields - Complete Merge Fix

## Problem

When submitting multiple form fields with the **same name** (`contextArrayJson`), only the **first value** was being extracted. The other values were ignored.

### Before (Broken)
```bash
curl -X POST ... \
  -F 'contextArrayJson={"CurrentYear":"Jan-May 2026"}' \
  -F 'contextArrayJson={"PriorYear":"Jan-May 2025"}' \
  -F 'contextArrayJson={"Store":"Window World of the Carolinas"}' \
  -F 'contextArrayJson={"Region":"Mid-Atlantic"}'

# Result: Only CurrentYear was extracted ?
# PriorYear, Store, Region were IGNORED
```

### Why It Happened

The old code did this:
```csharp
if (field.Value.Count > 0 && !string.IsNullOrWhiteSpace(field.Value[0]))
{
    var value = field.Value[0];  // ? Only takes FIRST value
    // process value
}
```

When ASP.NET Core receives multiple form fields with the same name, they're collected into a `StringValues` collection (an array-like object). The code only looked at index `[0]`, so all other values were lost.

## Solution

**Iterate through ALL values** in the `StringValues` collection, not just the first one:

```csharp
// Process ALL values for this field (not just [0])
foreach (var value in field.Value)
{
    if (string.IsNullOrWhiteSpace(value))
        continue;
    
    // Parse and merge each JSON object
    // ...
}
```

## How It Works Now

### Step-by-Step Processing

```
Request arrives with:
  -F 'contextArrayJson={"CurrentYear":"Jan-May 2026"}'
  -F 'contextArrayJson={"PriorYear":"Jan-May 2025"}'
  -F 'contextArrayJson={"Store":"Window World"}'
  -F 'contextArrayJson={"Region":"Mid-Atlantic"}'
         ?
Request.Form["contextArrayJson"] = StringValues collection with 4 items
         ?
Loop iteration 1:
  Parse {"CurrentYear":"Jan-May 2026"}
  Add to context: CurrentYear = "Jan-May 2026"
         ?
Loop iteration 2:
  Parse {"PriorYear":"Jan-May 2025"}
  Add to context: PriorYear = "Jan-May 2025"
         ?
Loop iteration 3:
  Parse {"Store":"Window World of the Carolinas"}
  Add to context: Store = "Window World of the Carolinas"
         ?
Loop iteration 4:
  Parse {"Region":"Mid-Atlantic"}
  Add to context: Region = "Mid-Atlantic"
         ?
Result Dictionary:
{
  "CurrentYear": "Jan-May 2026",
  "PriorYear": "Jan-May 2025",
  "Store": "Window World of the Carolinas",
  "Region": "Mid-Atlantic"
}
```

## Code Change

### Key Modification

**Old Code:**
```csharp
// Only processes field.Value[0]
if (field.Value.Count > 0 && !string.IsNullOrWhiteSpace(field.Value[0]))
{
    var value = field.Value[0];  // ? First value only
    // process single value
}
```

**New Code:**
```csharp
// Processes ALL values in the collection
foreach (var value in field.Value)  // ? Iterates ALL values
{
    if (string.IsNullOrWhiteSpace(value))
        continue;
    
    // Parse and merge each JSON object
    var flattenedJson = ParseComplexContextJson(value);
    foreach (var kvp in flattenedJson)
    {
        contextArray[kvp.Key] = kvp.Value;
    }
}
```

## Real-World Example

### Your Use Case: Period Data

```bash
curl -X POST "http://localhost:5000/api/reports/generate" \
  -H "Authorization: Bearer TOKEN" \
  -F "datasetId=12345678-1234-1234-1234-123456789012" \
  -F "csvFile=@sales.csv" \
  -F 'contextArrayJson={"CurrentYear":"Jan-May 2026"}' \
  -F 'contextArrayJson={"PriorYear":"Jan-May 2025"}' \
  -F 'contextArrayJson={"Store":"Window World of the Carolinas"}' \
  -F 'contextArrayJson={"Region":"Mid-Atlantic"}'
```

### Result

All fields are now available in context:

```csharp
contextArray = new Dictionary<string, string>
{
    { "CurrentYear", "Jan-May 2026" },
    { "PriorYear", "Jan-May 2025" },
    { "Store", "Window World of the Carolinas" },
    { "Region", "Mid-Atlantic" }
};
```

### Template Substitution

If your dataset has this prompt:
```
"Report for {{Store}} in {{Region}}
Current Year: {{CurrentYear}}
Prior Year: {{PriorYear}}"
```

**Result after substitution:**
```
"Report for Window World of the Carolinas in Mid-Atlantic
Current Year: Jan-May 2026
Prior Year: Jan-May 2025"
```

All variables are substituted correctly! ?

## Implementation Details

### What Changed

**File:** `src/vectorapp.Web.Host/Controllers/ReportsController.cs`

**Method:** `ExtractContextFromFormData()`

**Key Changes:**
1. Changed from checking single `field.Value[0]` to iterating `foreach (var value in field.Value)`
2. Each JSON object is parsed independently and merged into the context dictionary
3. Later values override earlier ones (if same key appears multiple times)
4. Improved logging to show each variable being added

### Handling Edge Cases

1. **Empty values:** Skipped with `if (string.IsNullOrWhiteSpace(value)) continue;`
2. **Invalid JSON:** Falls back to treating as plain string value
3. **Duplicate keys:** Later values override earlier ones (dictionary key behavior)
4. **Mixed JSON and plain:** Both types are handled correctly

## Logging Output

When processing your request, you'll see logs like:

```
[DEBUG] Added context variable 'CurrentYear' = 'Jan-May 2026' from JSON
[DEBUG] Parsed JSON field 'contextArrayJson' into 1 context variables
[DEBUG] Added context variable 'PriorYear' = 'Jan-May 2025' from JSON
[DEBUG] Parsed JSON field 'contextArrayJson' into 1 context variables
[DEBUG] Added context variable 'Store' = 'Window World of the Carolinas' from JSON
[DEBUG] Parsed JSON field 'contextArrayJson' into 1 context variables
[DEBUG] Added context variable 'Region' = 'Mid-Atlantic' from JSON
[DEBUG] Parsed JSON field 'contextArrayJson' into 1 context variables
[INFO] GenerateReport: Extracted 4 context variables from form fields
```

## Testing

### Using Postman

1. Create POST request to `/api/reports/generate`
2. Set Body to **form-data**
3. Add multiple `contextArrayJson` fields:

```
contextArrayJson | text | {"CurrentYear":"Jan-May 2026"}
contextArrayJson | text | {"PriorYear":"Jan-May 2025"}
contextArrayJson | text | {"Store":"Window World"}
contextArrayJson | text | {"Region":"Mid-Atlantic"}
```

4. Send request
5. All 4 values are now captured ?

### Using curl

```bash
curl -X POST "http://localhost:5000/api/reports/generate" \
  -H "Authorization: Bearer TOKEN" \
  -F "datasetId=..." \
  -F "csvFile=@file.csv" \
  -F 'contextArrayJson={"CurrentYear":"Jan-May 2026"}' \
  -F 'contextArrayJson={"PriorYear":"Jan-May 2025"}' \
  -F 'contextArrayJson={"Store":"Window World"}' \
  -F 'contextArrayJson={"Region":"Mid-Atlantic"}'
```

### Using PowerShell

```powershell
$form = @{
    datasetId = "..."
    csvFile = Get-Item "file.csv"
    contextArrayJson = @(
        '{"CurrentYear":"Jan-May 2026"}',
        '{"PriorYear":"Jan-May 2025"}',
        '{"Store":"Window World"}',
        '{"Region":"Mid-Atlantic"}'
    )
}

Invoke-WebRequest -Uri $uri -Method POST -Form $form
```

## How ASP.NET Core Handles Multiple Same-Named Fields

### StringValues Collection

```csharp
// When form has multiple "contextArrayJson" fields:
// -F 'contextArrayJson={"A":"1"}'
// -F 'contextArrayJson={"B":"2"}'
// -F 'contextArrayJson={"C":"3"}'

IFormCollection form = Request.Form;
StringValues values = form["contextArrayJson"];

// values is a StringValues (like a string[])
values.Count == 3;  // ?
values[0] == "{\"A\":\"1\"}";  // First
values[1] == "{\"B\":\"2\"}";  // Second
values[2] == "{\"C\":\"3\"}";  // Third

// The OLD code only used values[0] ?
// The NEW code iterates all: foreach (var value in values) ?
```

## Benefits

? **All fields captured** - No more lost data  
? **Flexible format** - Send as many contextArrayJson fields as needed  
? **Automatic merging** - All JSON objects combined into single dictionary  
? **Backward compatible** - Single field still works  
? **Better logging** - See each variable being added  

## Build Status

? **Build:** Successful  
? **Errors:** 0  
? **Warnings:** 0  

## Summary

The fix enables your exact use case:
- Send multiple `contextArrayJson` form fields
- Each JSON object is parsed independently
- All are merged into a single context dictionary
- Template substitution works perfectly with all variables

Now your Period comparison reports will work with all the data! ??

---

**Status:** ? Fixed  
**Build:** ? Successful  
**Ready for:** ? Testing
