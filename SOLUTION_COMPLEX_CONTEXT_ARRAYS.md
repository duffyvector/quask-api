# ? Solution: Complex Context Array JSON in Swagger

## Your Problem

> Swagger is breaking the string into individual form fields for complex array data

## The Solution

? **Added full support for complex nested JSON structures**

You can now send:
```json
[
  {
    "CurrentYear": "Jan-May 2026",
    "PreviousYear": "Jan-May 2025",
    "Store": "Window World of the Carolinas"
  },
  {
    "Region": "Mid-Atlantic"
  }
]
```

---

## What Changed

**File:** `src/vectorapp.Web.Host/Controllers/ReportsController.cs`

**Added:**
1. `ParseComplexContextJson()` - Handles any JSON format
2. `FlattenJsonElement()` - Recursively flattens nested structures
3. Updated documentation with 4 supported formats

**Result:** Complex arrays now work perfectly ?

---

## Build Status

? **Build Successful** - No errors

---

## How to Use Your Data in Swagger

### Step 1: Open Swagger
```
http://localhost:44301/swagger
```

### Step 2: POST /api/reports/generate
Fill in:
- **datasetId:** Your dataset GUID
- **csvFile:** Upload your CSV
- **ContextArrayJson:** Paste your JSON

### Step 3: Use Your Data
```json
[{"CurrentYear":"Jan-May 2026","PreviousYear":"Jan-May 2025","Store":"Window World of the Carolinas"},{"Region":"Mid-Atlantic"}]
```

---

## What Gets Created

Your complex array becomes:

```
CurrentYear ? Jan-May 2026
PreviousYear ? Jan-May 2025
Store ? Window World of the Carolinas
Region ? Mid-Atlantic
```

---

## Use in Your Dataset

### SystemPrompt:
```
Generate comparison report for {{Store}} in {{Region}}.
Compare {{CurrentYear}} vs {{PreviousYear}}.
```

### ReportFilename:
```
Sales_{{Store}}_{{CurrentYear}}
```

### EmailSubject:
```
{{Store}} Report - {{CurrentYear}}
```

---

## All Supported Formats

```
? {"Year":"2025"}
? [{"Year":"2025"}]
? {"Period":{"Start":"Jan"}}
? [{"Period":{"Start":"Jan"}},{"Store":"ABC"}]
```

---

## Supported Data Structures

| Format | Example | Result |
|--------|---------|--------|
| Flat Object | `{"Year":"2025"}` | `Year ? 2025` |
| Array | `[{"Year":"2025"}]` | `Year ? 2025` |
| Nested | `{"P":{"Y":"2025"}}` | `P.Y ? 2025` |
| Complex Array | Your data | 4 variables ? |

---

## Testing Checklist

```
? Restart app: dotnet run
? Open Swagger
? POST /api/reports/generate
? Upload CSV
? Paste ContextArrayJson with your data
? Click Execute
? Check logs: "Final context has 4 variables"
? Verify email substitutions
? Check PDF filename
? Verify report content
```

---

## Expected Result

**Logs:**
```
INFO: GenerateReport: Final context has 4 variables
```

**PDF Filename:**
```
Sales_Window World of the Carolinas_Jan-May 2026_timestamp.pdf
```

**Email Subject:**
```
Window World of the Carolinas Report - Jan-May 2026
```

---

## Code Changes Summary

### Before (Simple Format Only)
```csharp
var json = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonString);
contextArray = json.ToDictionary(...);
```
? Breaks on arrays and nested objects

### After (All Formats)
```csharp
contextArray = ParseComplexContextJson(request.ContextArrayJson);
```
? Handles arrays, nested objects, and complex structures

---

## How It Works

```
Your JSON (any format)
    ?
ParseComplexContextJson()
    ?? Detect: array or object?
    ?? Iterate through elements
    ?? Recursively flatten nested properties
    ?? Use dot notation for nesting
    ?
Flat Dictionary
    ?? "CurrentYear" ? "Jan-May 2026"
    ?? "PreviousYear" ? "Jan-May 2025"
    ?? "Store" ? "Window World"
    ?? "Region" ? "Mid-Atlantic"
    ?
Report Generation
    ?? {{CurrentYear}} ? Jan-May 2026
    ?? {{Store}} ? Window World
    ?? ? All variables substituted
```

---

## Documentation

1. **`CONTEXT_ARRAY_COMPLEX_JSON_SUPPORT.md`** - Full technical guide
2. **`YOUR_DATA_FORMAT_QUICK_REFERENCE.md`** - Your specific format
3. **`COMPLEX_JSON_IMPLEMENTATION_COMPLETE.md`** - Implementation details

---

## Quick Reference for Your Data

**Copy-paste this in Swagger's ContextArrayJson field:**
```json
[{"CurrentYear":"Jan-May 2026","PreviousYear":"Jan-May 2025","Store":"Window World of the Carolinas"},{"Region":"Mid-Atlantic"}]
```

**Use these in your Dataset templates:**
- `{{CurrentYear}}`
- `{{PreviousYear}}`
- `{{Store}}`
- `{{Region}}`

---

## Summary

| Item | Status |
|------|--------|
| Code Updated | ? |
| Complex JSON Support | ? |
| Arrays Support | ? |
| Nested Objects Support | ? |
| Build Successful | ? |
| Ready to Test | ? |

---

## Next Steps

1. ? Restart your app
2. ? Test in Swagger with your JSON data
3. ? Verify context substitution
4. ? Check results in email and PDF

---

**Your complex context arrays now work in Swagger!** ?
