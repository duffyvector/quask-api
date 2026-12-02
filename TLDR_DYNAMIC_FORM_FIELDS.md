# Dynamic Form Fields - TL;DR (Too Long; Didn't Read)

## What You Asked For

> "Isn't there a way to look at the form fields and add them all to a single array? I don't think I need contextFields, because they should be part of the contextArray."

**You're absolutely right!** ?

## What We Did

Removed the confusing `contextArrayJson` and `contextFields` parameters and replaced them with **automatic dynamic form field extraction**.

## The Simple Version

### Before (Confusing)
```bash
curl -X POST ... \
  -F "datasetId=..." \
  -F "csvFile=@file.csv" \
  -F "contextArrayJson={...}"   ? Special parameter
  -F "contextFields={...}"       ? Another special parameter
```

### After (Clean)
```bash
curl -X POST ... \
  -F "datasetId=..." \
  -F "csvFile=@file.csv" \
  -F "Region=Northeast" \
  -F "Store=ABC Windows" \
  -F "Year=2024"
```

**Every extra form field automatically becomes a context variable!**

## How It Works

1. You submit form fields: `Region`, `Store`, `Year`, etc.
2. Controller receives them and ignores `datasetId` and `csvFile`
3. Everything else becomes a context variable: `context["Region"]="Northeast"`, etc.
4. If a field has JSON, it's auto-flattened
5. Template variables are substituted as usual

## Code Change

```csharp
// ONE method does all the work:
private Dictionary<string, string> ExtractContextFromFormData()
{
    var contextArray = new Dictionary<string, string>();
    var skipFields = new[] { "datasetId", "csvFile" };
    
    foreach (var field in Request.Form)
    {
        // Skip reserved fields
        if (skipFields.Contains(field.Key.ToLower()))
            continue;
        
        // Add everything else to context
        contextArray[field.Key] = field.Value[0];
        
        // Auto-flatten if it's JSON
        if (isJson) {
            flattenedJson.ForEach(kvp => contextArray[kvp.Key] = kvp.Value);
        }
    }
    
    return contextArray;
}
```

Done! ??

## Benefits

| Benefit | How |
|---------|-----|
| **Simpler** | No more choosing between parameters |
| **Intuitive** | Field name = context variable name |
| **Cleaner** | Removed whole DTO class |
| **Flexible** | Add any field you want |
| **Still works** | JSON auto-flattening included |

## Real-World Example

### Dataset Template
```
Report for {{Store}} in {{Region}} - {{Year}}
```

### Form Submission
```bash
-F "Store=ABC Windows"
-F "Region=Northeast"
-F "Year=2024"
```

### Result
```
"Report for ABC Windows in Northeast - 2024"
```

Super simple! ?

## Testing

### Postman
```
Body ? form-data
datasetId  | 12345...
csvFile    | report.csv
Store      | ABC Windows
Region     | Northeast
Year       | 2024
```

### Swagger
Add as many fields as you need using the "+ Add parameter" button

### curl
```bash
curl -X POST ... \
  -F "datasetId=..." \
  -F "csvFile=@file.csv" \
  -F "Store=ABC Windows" \
  -F "Region=Northeast" \
  -F "Year=2024"
```

## One Important Thing

**Reserved field names** (automatically skipped):
- `datasetId` - Used for the dataset
- `csvFile` - Used for the CSV file

Use anything else and it becomes a context variable!

## Build Status

? Build successful  
? No errors  
? No warnings  

## Files Changed

- `src/vectorapp.Web.Host/Controllers/ReportsController.cs` (simplified!)

## That's It!

**Old approach:** Complex parameter coordination  
**New approach:** Just add form fields  
**Result:** Much cleaner, much simpler! ??

---

**You nailed it!** This is a better design. Everything is now a simple form field that becomes a context variable. No special parameters, no confusion.

Ready to use! ?
