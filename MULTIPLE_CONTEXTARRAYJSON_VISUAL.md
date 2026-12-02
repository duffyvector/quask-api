# Multiple contextArrayJson Fields - Visual Explanation

## The Problem Visualized

### Form Submission
```
POST /api/reports/generate (multipart/form-data)
????????????????????????????????????????????????????????????
? datasetId: 12345678-1234-...                             ?
? csvFile: @sales.csv                                      ?
? contextArrayJson: {"CurrentYear":"Jan-May 2026"}         ?
? contextArrayJson: {"PriorYear":"Jan-May 2025"}           ?
? contextArrayJson: {"Store":"Window World of Carolinas"}  ?
? contextArrayJson: {"Region":"Mid-Atlantic"}              ?
????????????????????????????????????????????????????????????
                          ?
              (Arrives at Controller)
                          ?
Request.Form["contextArrayJson"] = StringValues Collection
    [0] = {"CurrentYear":"Jan-May 2026"}
    [1] = {"PriorYear":"Jan-May 2025"}
    [2] = {"Store":"Window World of Carolinas"}
    [3] = {"Region":"Mid-Atlantic"}
```

### Before (Broken)
```
StringValues Collection: [4 items]
         ?
field.Value[0] ? ONLY THIS IS EXTRACTED ?
         ?
"{"CurrentYear":"Jan-May 2026"}"
         ?
Parse JSON
         ?
contextArray = {
    { "CurrentYear", "Jan-May 2026" }
}

? Items [1], [2], [3] IGNORED!
```

### After (Fixed)
```
StringValues Collection: [4 items]
         ?
foreach (var value in field.Value) ? ALL VALUES PROCESSED ?
    ?? value[0] = {"CurrentYear":"Jan-May 2026"}
    ?? value[1] = {"PriorYear":"Jan-May 2025"}
    ?? value[2] = {"Store":"Window World of Carolinas"}
    ?? value[3] = {"Region":"Mid-Atlantic"}
         ?
Parse each JSON and merge
         ?
contextArray = {
    { "CurrentYear", "Jan-May 2026" },
    { "PriorYear", "Jan-May 2025" },
    { "Store", "Window World of Carolinas" },
    { "Region", "Mid-Atlantic" }
}

? ALL VALUES CAPTURED!
```

## Code Flow Comparison

### Before (Problem)
```
Request arrives
    ?
ExtractContextFromFormData()
    ?? Loop through Request.Form
    ?? Find "contextArrayJson" field
    ?? Get field.Value (StringValues with 4 items)
    ?? Check field.Value.Count > 0? YES
    ?? Access field.Value[0] ? STOP HERE ?
    ?? Process only first value
    ?? Return contextArray with 1 item ?
         ?
contextArray = { "CurrentYear" }  ? INCOMPLETE
```

### After (Fixed)
```
Request arrives
    ?
ExtractContextFromFormData()
    ?? Loop through Request.Form
    ?? Find "contextArrayJson" field
    ?? Get field.Value (StringValues with 4 items)
    ?? foreach (var value in field.Value) ? LOOP ALL VALUES ?
    ?   ?? Iteration 1: Process {"CurrentYear":...}
    ?   ?? Iteration 2: Process {"PriorYear":...}
    ?   ?? Iteration 3: Process {"Store":...}
    ?   ?? Iteration 4: Process {"Region":...}
    ?? Merge all into dictionary
    ?? Return contextArray with 4 items ?
         ?
contextArray = {
    "CurrentYear",
    "PriorYear",
    "Store",
    "Region"
}  ? COMPLETE
```

## StringValues Collection Explanation

### What is StringValues?

```csharp
// When form has multiple fields with SAME name:
// <input name="tags" value="C#" />
// <input name="tags" value="ASP.NET" />
// <input name="tags" value=".NET 9" />

// ASP.NET Core collects them into StringValues:
StringValues tags = Request.Form["tags"];

// It's an IEnumerable<string> with array-like access:
tags[0] = "C#"
tags[1] = "ASP.NET"
tags[2] = ".NET 9"
tags.Count = 3

// The OLD code only used [0]:
var first = tags[0];  // ? "C#" only
// Lost "ASP.NET" and ".NET 9"

// The NEW code uses foreach:
foreach (var tag in tags)  // ? All 3 values
{
    // Process tag
}
```

## Your Use Case: Period Comparison

### Scenario
You want to compare two periods (Current Year vs Prior Year) with region/store filters.

```
Prompt: "Compare {{CurrentYear}} ({{CurrentYear_Label}}) 
         vs {{PriorYear}} ({{PriorYear_Label}}) 
         for {{Store}} in {{Region}}"
```

### Form Submission
```bash
-F 'contextArrayJson={"CurrentYear":"Jan-May 2026"}'
-F 'contextArrayJson={"CurrentYear_Label":"2026 YTD"}'
-F 'contextArrayJson={"PriorYear":"Jan-May 2025"}'
-F 'contextArrayJson={"PriorYear_Label":"2025 YTD"}'
-F 'contextArrayJson={"Store":"Window World of Carolinas"}'
-F 'contextArrayJson={"Region":"Mid-Atlantic"}'
```

### Processing
```
Processing contextArrayJson fields:

Iteration 1: {"CurrentYear":"Jan-May 2026"}
  ? Parse and flatten
  ?? Add CurrentYear = "Jan-May 2026"

Iteration 2: {"CurrentYear_Label":"2026 YTD"}
  ? Parse and flatten
  ?? Add CurrentYear_Label = "2026 YTD"

Iteration 3: {"PriorYear":"Jan-May 2025"}
  ? Parse and flatten
  ?? Add PriorYear = "Jan-May 2025"

Iteration 4: {"PriorYear_Label":"2025 YTD"}
  ? Parse and flatten
  ?? Add PriorYear_Label = "2025 YTD"

Iteration 5: {"Store":"Window World of Carolinas"}
  ? Parse and flatten
  ?? Add Store = "Window World of Carolinas"

Iteration 6: {"Region":"Mid-Atlantic"}
  ? Parse and flatten
  ?? Add Region = "Mid-Atlantic"
```

### Result
```csharp
contextArray = {
    "CurrentYear": "Jan-May 2026",
    "CurrentYear_Label": "2026 YTD",
    "PriorYear": "Jan-May 2025",
    "PriorYear_Label": "2025 YTD",
    "Store": "Window World of Carolinas",
    "Region": "Mid-Atlantic"
}
```

### Template Substitution
```
Original:
"Compare {{CurrentYear}} ({{CurrentYear_Label}}) 
 vs {{PriorYear}} ({{PriorYear_Label}}) 
 for {{Store}} in {{Region}}"

After substitution:
"Compare Jan-May 2026 (2026 YTD)
 vs Jan-May 2025 (2025 YTD)
 for Window World of Carolinas in Mid-Atlantic"
```

Perfect! ?

## Data Structure

### Old (Broken)
```
Request.Form["contextArrayJson"]
?? [0] = {"CurrentYear":"Jan-May 2026"}  ? USED ?
?? [1] = {"PriorYear":"Jan-May 2025"}    ? IGNORED ?
?? [2] = {"Store":"Window World"}        ? IGNORED ?
?? [3] = {"Region":"Mid-Atlantic"}       ? IGNORED ?
                  ?
    contextArray (incomplete):
    { "CurrentYear": "Jan-May 2026" }
```

### New (Fixed)
```
Request.Form["contextArrayJson"]
?? [0] = {"CurrentYear":"Jan-May 2026"}  ? USED ?
?? [1] = {"PriorYear":"Jan-May 2025"}    ? USED ?
?? [2] = {"Store":"Window World"}        ? USED ?
?? [3] = {"Region":"Mid-Atlantic"}       ? USED ?
                  ?
    contextArray (complete):
    {
        "CurrentYear": "Jan-May 2026",
        "PriorYear": "Jan-May 2025",
        "Store": "Window World",
        "Region": "Mid-Atlantic"
    }
```

## Summary

| Aspect | Before | After |
|--------|--------|-------|
| **Values processed** | 1 (first only) | All |
| **contextArrayJson #1** | ? | ? |
| **contextArrayJson #2** | ? | ? |
| **contextArrayJson #3** | ? | ? |
| **contextArrayJson #4** | ? | ? |
| **Template substitution** | Incomplete | Complete |
| **Result** | 1 variable | All variables |

---

**Status:** ? Fixed  
**Build:** ? Successful
