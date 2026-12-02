# Multiple contextArrayJson Fields - Quick Fix Reference

## Problem
Multiple form fields with the same name (`contextArrayJson`) were only merging the **first** value. Other values were ignored.

## Solution
Changed from processing only `field.Value[0]` to iterating **all** values: `foreach (var value in field.Value)`

## Before vs After

### Before (Broken)
```bash
-F 'contextArrayJson={"CurrentYear":"Jan-May 2026"}' \
-F 'contextArrayJson={"PriorYear":"Jan-May 2025"}' \
-F 'contextArrayJson={"Store":"Window World"}' \
-F 'contextArrayJson={"Region":"Mid-Atlantic"}'

Result: Only CurrentYear ?
PriorYear, Store, Region LOST ?
```

### After (Fixed)
```bash
-F 'contextArrayJson={"CurrentYear":"Jan-May 2026"}' \
-F 'contextArrayJson={"PriorYear":"Jan-May 2025"}' \
-F 'contextArrayJson={"Store":"Window World"}' \
-F 'contextArrayJson={"Region":"Mid-Atlantic"}'

Result: 
  CurrentYear = "Jan-May 2026" ?
  PriorYear = "Jan-May 2025" ?
  Store = "Window World" ?
  Region = "Mid-Atlantic" ?
```

## What Changed

### Old Code
```csharp
if (field.Value.Count > 0 && !string.IsNullOrWhiteSpace(field.Value[0]))
{
    var value = field.Value[0];  // ? Only first value
    // process
}
```

### New Code
```csharp
foreach (var value in field.Value)  // ? ALL values
{
    if (string.IsNullOrWhiteSpace(value))
        continue;
    
    // process each value
    var flattenedJson = ParseComplexContextJson(value);
    foreach (var kvp in flattenedJson)
    {
        contextArray[kvp.Key] = kvp.Value;
    }
}
```

## File Modified

`src/vectorapp.Web.Host/Controllers/ReportsController.cs`

## How to Use

### Postman
```
Body ? form-data
contextArrayJson | text | {"CurrentYear":"Jan-May 2026"}
contextArrayJson | text | {"PriorYear":"Jan-May 2025"}
contextArrayJson | text | {"Store":"Window World"}
contextArrayJson | text | {"Region":"Mid-Atlantic"}
```

### curl
```bash
curl -X POST ... \
  -F 'contextArrayJson={"CurrentYear":"Jan-May 2026"}' \
  -F 'contextArrayJson={"PriorYear":"Jan-May 2025"}' \
  -F 'contextArrayJson={"Store":"Window World"}' \
  -F 'contextArrayJson={"Region":"Mid-Atlantic"}'
```

### PowerShell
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

## Result

All context variables available for template substitution:

```
Dataset Prompt:
"Report for {{Store}} in {{Region}}
Current Year: {{CurrentYear}} | Prior Year: {{PriorYear}}"

Result after substitution:
"Report for Window World in Mid-Atlantic
Current Year: Jan-May 2026 | Prior Year: Jan-May 2025"
```

## Build Status
? Successful

## Key Points

? Send as many contextArrayJson fields as needed  
? Each JSON object parsed independently  
? All merged into single context dictionary  
? Backward compatible with single field  
? Later values override earlier ones (if same key)  

Done! ??
