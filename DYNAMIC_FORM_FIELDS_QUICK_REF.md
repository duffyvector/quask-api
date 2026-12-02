# Dynamic Form Fields - Quick Reference

## The Change

**Removed:** Separate `contextArrayJson` and `contextFields` parameters  
**Added:** Automatic extraction of ALL form fields as context variables

## How to Use

### Simple Way (Recommended)
```bash
curl -X POST "http://localhost:5000/api/reports/generate" \
  -H "Authorization: Bearer TOKEN" \
  -F "datasetId=YOUR_GUID" \
  -F "csvFile=@your_file.csv" \
  -F "Region=Northeast" \
  -F "Store=ABC Windows" \
  -F "Year=2024"
```

**Any field you add becomes a context variable!**

### With JSON (Auto-Flattened)
```bash
-F "metadata={\"department\":\"sales\",\"manager\":\"John\"}"

# Becomes:
# context["metadata.department"] = "sales"
# context["metadata.manager"] = "John"
```

### Postman
```
Method: POST
URL: localhost:5000/api/reports/generate

Body ? form-data
datase tId       | text | YOUR_GUID
csvFile          | file | your_file.csv
Region           | text | Northeast
Store            | text | ABC Windows
Year             | text | 2024
Department       | text | Sales
```

## Reserved Fields (Can't Use as Context)
- `datasetId` ? Used to identify dataset
- `csvFile` ? Used for CSV file

Everything else is a context variable!

## Examples

### Swagger
```
POST /api/reports/generate

[datasetId] [YOUR_GUID]
[csvFile]   [Select file]
+ Add parameter ? Region ? Northeast
+ Add parameter ? Store ? ABC Windows
+ Add parameter ? Year ? 2024
```

### PowerShell
```powershell
$form = @{
    datasetId = "YOUR_GUID"
    csvFile = Get-Item "file.csv"
    Region = "Northeast"
    Store = "ABC Windows"
    Year = "2024"
}

Invoke-WebRequest -Uri $uri -Method POST -Form $form
```

## Before vs After

### Before (Complex)
```bash
# You had to choose:
-F "contextArrayJson={...}"      # Option 1
-F "contextFields={...}"         # Option 2
# And remember which one takes precedence
```

### After (Simple)
```bash
# Just add fields:
-F "Region=Northeast"            # Done!
-F "Store=ABC"                   # Done!
-F "Year=2024"                   # Done!
```

## Features

| Feature | Works? |
|---------|--------|
| Simple form fields | ? Yes |
| JSON in form field | ? Yes (auto-flattened) |
| Unlimited fields | ? Yes |
| Case-sensitive names | ? Yes |
| Auto-flattening nested JSON | ? Yes |
| Error handling | ? Yes |

## What Gets Extracted

```
Form Field Name          ? Context Variable Name
???????????????????????????????????????????????
Region                   ? Region
Store                    ? Store
Year                     ? Year
Department               ? Department
metadata.department      ? metadata.department
metadata.period.start    ? metadata.period.start

Skipped:
datasetId                ? (Reserved - used for dataset)
csvFile                  ? (Reserved - used for CSV file)
```

## Logging

When you submit a report, you'll see:
```
[INFO] Extracted 5 context variables from form fields
[DEBUG] Added context variable 'Region' = 'Northeast'
[DEBUG] Added context variable 'Store' = 'ABC Windows'
[DEBUG] Added context variable 'Year' = '2024'
[DEBUG] Parsed JSON field 'metadata' into 3 context variables
```

## Error Handling

- **Missing required fields** ? Returns error (works same as before)
- **Invalid JSON in form field** ? Treated as plain string (no error)
- **Reserved field names** ? Automatically skipped
- **Case sensitivity** ? Preserved (Region ? region)

## Real-World Example

### Dataset Configuration
```
SystemPrompt: "Generate Q{{Year}} report for {{Store}} in {{Region}}"
ReportHeader: "{{Store}} - {{Region}}"
ReportFooter: "Report prepared for {{Department}}"
```

### Form Submission
```bash
-F "datasetId=12345678-..."
-F "csvFile=@sales.csv"
-F "Year=4"
-F "Store=ABC Windows"
-F "Region=Northeast"
-F "Department=Sales & Marketing"
```

### Result
System prompt becomes:
```
"Generate Q4 report for ABC Windows in Northeast"
```

Header shows:
```
"ABC Windows - Northeast"
```

Footer shows:
```
"Report prepared for Sales & Marketing"
```

## Migration Checklist

- ? Update endpoint calls to use direct form fields
- ? Remove contextArrayJson logic from clients
- ? Remove contextFields logic from clients
- ? Add form fields for each context variable
- ? Test in Swagger/Postman
- ? Verify context variables work in templates

## Build Status
? Successful - No errors or warnings

---

**TL;DR:** Instead of `contextArrayJson` and `contextFields`, just add any form field you want and it automatically becomes a context variable. Much simpler!
