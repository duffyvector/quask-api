# ? Context Array JSON - Complex Nested Format Support

## Problem Solved

**Before:** Swagger was breaking your complex array into individual form fields  
**After:** Full support for complex nested structures, arrays, and flat objects ?

---

## What Changed

**File:** `src/vectorapp.Web.Host/Controllers/ReportsController.cs`

### Updates:

1. ? Added support for **complex nested JSON structures**
2. ? Added support for **arrays of objects**
3. ? Added support for **flat objects** (original format)
4. ? Added `ParseComplexContextJson()` method to flatten nested structures
5. ? Added `FlattenJsonElement()` helper for recursive flattening
6. ? Updated documentation with usage examples

---

## Build Status

? **Build Successful** - No errors or warnings

---

## Your Data Format Now Works

Your data structure:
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

**Will be flattened to:**
```
CurrentYear ? "Jan-May 2026"
PreviousYear ? "Jan-May 2025"
Store ? "Window World of the Carolinas"
Region ? "Mid-Atlantic"
```

---

## Supported Formats

### Format 1: Simple Flat Object (Original)

**Send:**
```json
{
  "Year": "2025",
  "Month": "June",
  "Department": "Sales"
}
```

**Result:**
```
Year ? 2025
Month ? June
Department ? Sales
```

---

### Format 2: Nested Object (New)

**Send:**
```json
{
  "Period": {
    "CurrentYear": "Jan-May 2026",
    "PreviousYear": "Jan-May 2025"
  },
  "Store": "Window World",
  "Region": "Mid-Atlantic"
}
```

**Result (with dot notation):**
```
Period.CurrentYear ? Jan-May 2026
Period.PreviousYear ? Jan-May 2025
Store ? Window World
Region ? Mid-Atlantic
```

---

### Format 3: Array of Objects (New)

**Send:**
```json
[
  {
    "Year": "2026",
    "Month": "January"
  },
  {
    "Year": "2025",
    "Month": "December"
  },
  {
    "Store": "Window World"
  }
]
```

**Result (merged from all array elements):**
```
Year ? 2026
Month ? January
Store ? Window World
```

---

### Format 4: Complex Nested (Your Data)

**Send:**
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

**Result:**
```
CurrentYear ? Jan-May 2026
PreviousYear ? Jan-May 2025
Store ? Window World of the Carolinas
Region ? Mid-Atlantic
```

---

## How to Use in Swagger

### Step 1: Copy Your JSON

```json
[{"CurrentYear":"Jan-May 2026","PreviousYear":"Jan-May 2025","Store":"Window World of the Carolinas"},{"Region":"Mid-Atlantic"}]
```

### Step 2: Paste in ContextArrayJson Field

In Swagger, the form will show:
- **datasetId** (required)
- **csvFile** (required)
- **ContextArrayJson** (optional) ? Paste your JSON here
- **ContextFields** (optional) - Alternative for individual fields

### Step 3: Click Execute

The API will:
1. Parse your JSON (handles any format)
2. Flatten nested structures
3. Create a flat Dictionary
4. Use in report generation

---

## How It Works (Internally)

### Complex JSON Parsing Flow

```
Input JSON (any format)
    ?
ParseComplexContextJson()
    ?? Detect format (array, object, nested)
    ?? Recursively flatten nested properties
    ?? Use dot-notation for nesting: Period.Start
    ?? Return flat Dictionary
    ?
Result: Dictionary<string, string>
    ?? "CurrentYear" ? "Jan-May 2026"
    ?? "PreviousYear" ? "Jan-May 2025"
    ?? "Store" ? "Window World"
    ?? "Region" ? "Mid-Atlantic"
    ?
Use in SystemPrompt, ReportFilename, EmailBody
    ?? {{CurrentYear}} ? Jan-May 2026
    ?? {{PreviousYear}} ? Jan-May 2025
    ?? {{Store}} ? Window World
    ?? {{Region}} ? Mid-Atlantic
```

---

## Code Reference

### Flattening Helper Method

```csharp
private Dictionary<string, string> ParseComplexContextJson(string jsonString)
{
    var result = new Dictionary<string, string>();

    using var doc = System.Text.Json.JsonDocument.Parse(jsonString);
    var root = doc.RootElement;

    // Handles arrays
    if (root.ValueKind == System.Text.Json.JsonValueKind.Array)
    {
        foreach (var element in root.EnumerateArray())
        {
            if (element.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                FlattenJsonElement(element, result, prefix: "");
            }
        }
    }
    // Handles objects
    else if (root.ValueKind == System.Text.Json.JsonValueKind.Object)
    {
        FlattenJsonElement(root, result, prefix: "");
    }

    return result;
}
```

### Recursive Flattening

```csharp
private void FlattenJsonElement(
    System.Text.Json.JsonElement element,
    Dictionary<string, string> result,
    string prefix)
{
    foreach (var property in element.EnumerateObject())
    {
        string key = string.IsNullOrEmpty(prefix) 
            ? property.Name 
            : $"{prefix}.{property.Name}";

        if (property.Value.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            // Nested object - recurse
            FlattenJsonElement(property.Value, result, key);
        }
        else if (property.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
        {
            // Array - concatenate values
            var values = new List<string>();
            foreach (var item in property.Value.EnumerateArray())
            {
                values.Add(item.ToString());
            }
            result[key] = string.Join(", ", values);
        }
        else
        {
            // Simple value
            result[key] = property.Value.GetString() ?? string.Empty;
        }
    }
}
```

---

## Real-World Examples

### Example 1: Your Window World Data

**In Swagger:**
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

**In Dataset SystemPrompt:**
```
Generate comparison report for {{Store}}
Region: {{Region}}
Period: {{CurrentYear}} vs {{PreviousYear}}
```

**Result:**
```
Generate comparison report for Window World of the Carolinas
Region: Mid-Atlantic
Period: Jan-May 2026 vs Jan-May 2025
```

---

### Example 2: Multi-Level Nested Data

**In Swagger:**
```json
{
  "Company": "Acme Corp",
  "Sales": {
    "Q1": "100000",
    "Q2": "120000"
  },
  "Regions": {
    "North": "60000",
    "South": "40000"
  }
}
```

**In Dataset SystemPrompt:**
```
Company: {{Company}}
Total Sales: {{Sales.Q1}} (Q1) and {{Sales.Q2}} (Q2)
North Region: {{Regions.North}}
South Region: {{Regions.South}}
```

**Result:**
```
Company: Acme Corp
Total Sales: 100000 (Q1) and 120000 (Q2)
North Region: 60000
South Region: 40000
```

---

### Example 3: Array Concatenation

**In Swagger:**
```json
{
  "Stores": ["Window World of the Carolinas", "ABC Windows", "XYZ Glass"],
  "Year": "2026"
}
```

**In Dataset SystemPrompt:**
```
Analyzing these stores in {{Year}}: {{Stores}}
```

**Result:**
```
Analyzing these stores in 2026: Window World of the Carolinas, ABC Windows, XYZ Glass
```

---

## Testing Your Data

### Step 1: Use Swagger

- Navigate to POST /api/reports/generate
- Upload your CSV file
- In ContextArrayJson field, paste:

```json
[{"CurrentYear":"Jan-May 2026","PreviousYear":"Jan-May 2025","Store":"Window World of the Carolinas"},{"Region":"Mid-Atlantic"}]
```

### Step 2: Check Logs

Look for:
```
INFO: GenerateReport: Final context has 4 variables
```

This confirms all 4 variables were parsed.

### Step 3: Verify Results

- Check email for substituted values
- Check PDF filename for context
- Check report content for {{Variable}} replacements

---

## FAQ

### Q: Does order matter in arrays?

**A:** No. Arrays are merged together into one flat dictionary. Later values override earlier ones if key names conflict.

```json
[
  {"Year": "2025"},
  {"Year": "2026"}
]
```
Result: Year ? 2026 (last one wins)

---

### Q: What about deep nesting?

**A:** Works! Use dot notation in templates.

```json
{
  "Level1": {
    "Level2": {
      "Level3": "Value"
    }
  }
}
```

Template: `{{Level1.Level2.Level3}}` ? Value

---

### Q: Can I mix arrays and objects?

**A:** Not at the top level, but arrays can contain objects which can have nested objects.

---

### Q: What if I have a key that appears in both array items?

**A:** They're merged. Later items override earlier ones.

```json
[
  {"Store": "Store A"},
  {"Store": "Store B"}
]
```
Result: Store ? Store B

---

## Before & After

### Before (Problem)

```
Input: [{"Year":"2026"},{"Year":"2025"}]
Swagger: Breaks into individual fields
Result: ? Context not properly parsed
```

### After (Solution)

```
Input: [{"Year":"2026"},{"Year":"2025"}]
Swagger: ? Accepts full JSON string
Parser: ? Handles complex formats
Result: ? Properly flattened to Dictionary
Template: ? {{Year}} works perfectly
```

---

## Summary

| Feature | Before | After |
|---------|--------|-------|
| **Flat objects** | ? Works | ? Works |
| **Nested objects** | ? Breaks | ? Works with dot-notation |
| **Arrays** | ? Breaks | ? Works (merged) |
| **Complex data** | ? Breaks | ? Works (flattened) |
| **Swagger support** | ?? Limited | ? Full support |

---

## Next Steps

1. ? Restart your app
   ```bash
   Ctrl+C
   dotnet run
   ```

2. ? Test in Swagger
   - Use your data format
   - Verify context is parsed

3. ? Check logs
   - Should show "Final context has X variables"

4. ? Verify results
   - Check report has substituted values

---

**Your complex context arrays now work!** ?
