# ? Context Array JSON - Complete Answer

## Your Question

> When generating a report, the context array doesn't seem to be getting merged. What should the input of the contextArrayJson be?

## The Answer

The `contextArrayJson` should be a **JSON string** with key-value pairs:

```json
{
  "Year": "2025",
  "Month": "June",
  "Department": "Sales"
}
```

---

## How It Works

### 1. You Send
```json
ContextArrayJson: {"Year":"2025","Department":"Sales"}
```

### 2. Controller Parses
```csharp
Dictionary<string, string> contextArray = {
  {"Year", "2025"},
  {"Department", "Sales"}
}
```

### 3. Report Executor Uses

In your Dataset:
- **SystemPrompt:** `"Generate {{Year}} {{Department}} report"`
- **Result:** `"Generate 2025 Sales report"`

In your Dataset:
- **ReportFilename:** `"Report_{{Year}}_{{Department}}"`
- **Result:** `"Report_2025_Sales_timestamp.pdf"`

In your Dataset:
- **EmailSubject:** `"{{Year}} {{Department}} Report"`
- **Result:** `"2025 Sales Report"`

---

## Key Rules

### 1. Valid JSON Format
```
? {"Year":"2025","Month":"June"}
? {Year:"2025",Month:"June"}      (missing quotes on keys)
? {"Year":2025,"Month":June}       (missing quotes on values)
? {"Year":"2025","Month":"June",}  (trailing comma)
```

### 2. Case-Sensitive Variable Names
```
Dataset has: {{Year}}
? JSON: {"Year":"2025"}              (matches)
? JSON: {"year":"2025"}              (doesn't match)
```

### 3. Variables Must Be in Template
```
Dataset has: SystemPrompt = "Report for {{Department}}"
? JSON: {"Department":"Sales"}        (will be substituted)
? JSON: {"Year":"2025"}               (won't be used)
```

---

## Quick Examples

### Example 1: Annual Report
**Send:**
```json
{"Year":"2025"}
```

**Dataset SystemPrompt:** `"{{Year}} Annual Report"`  
**Result:** `"2025 Annual Report"`

---

### Example 2: Department Report
**Send:**
```json
{"Department":"Sales","Quarter":"Q2","Year":"2025"}
```

**Dataset SystemPrompt:** 
```
Generate a {{Quarter}} {{Year}} report for {{Department}}
```

**Result:** 
```
Generate a Q2 2025 report for Sales
```

---

### Example 3: Customer Report
**Send:**
```json
{"CustomerName":"Acme Corp","Manager":"John Smith","Period":"June 2025"}
```

**Dataset SystemPrompt:**
```
Report for {{CustomerName}}
Prepared by: {{Manager}}
Period: {{Period}}
```

**Result:**
```
Report for Acme Corp
Prepared by: John Smith
Period: June 2025
```

---

## In Swagger

1. **datasetId** field: Your dataset GUID
2. **csvFile** field: Upload your CSV
3. **ContextArrayJson** field: Paste JSON here

```
{"Year":"2025","Month":"June","Department":"Sales"}
```

---

## Why Merging Might Not Work

### ? Problem 1: Invalid JSON
```json
{Year:"2025"}  ? Keys must be quoted
```
**Fix:** Use valid JSON: `{"Year":"2025"}`

### ? Problem 2: Variable Names Don't Match
```
Dataset has: {{Year}}
You send: {"year":"2025"}  ? lowercase y
```
**Fix:** Use matching case: `{"Year":"2025"}`

### ? Problem 3: Template Has No Variables
```
Dataset SystemPrompt: "Generate a report"  ? No {{Variables}}
```
**Fix:** Add to template: `"Generate a {{Year}} report"`

### ? Problem 4: Not Sending Context
```
ContextArrayJson: (empty)
```
**Fix:** Send JSON: `{"Year":"2025"}`

---

## Verification Checklist

```
? JSON is valid (test on jsonlint.com)
? Variable names exactly match template (case-sensitive)
? All values are strings with quotes
? ContextArrayJson field is populated
? Dataset template has {{Variables}}
? Logs show "System prompt merged with X context variables"
```

---

## Full Working Example

### Step 1: Create Dataset
```
Name: Annual Report
SystemPrompt: "Generate {{Year}} annual report for {{Department}}"
ReportFilename: "Annual_Report_{{Year}}"
EmailSubject: "{{Year}} Report - {{Department}}"
```

### Step 2: Use in Swagger
```
datasetId: {your-guid}
csvFile: sales.csv
ContextArrayJson: {"Year":"2025","Department":"Sales"}
```

### Step 3: Results
```
? Report filename: Annual_Report_2025_timestamp.pdf
? Email subject: 2025 Report - Sales
? Report content: "Generate 2025 annual report for Sales"
```

---

## Troubleshooting Flow

```
Is context being merged?
?
?? NO ? Check logs
?        ?? "Parsed 0 context variables" ? Send ContextArrayJson
?        ?? "merged with 0" ? Add {{Variables}} to template
?        ?? JSON parse error ? Fix JSON format
?
?? YES ? Context working! ?
```

---

## Documentation References

- **`CONTEXT_ARRAY_JSON_FORMAT_COMPLETE_GUIDE.md`** - Full guide
- **`CONTEXT_ARRAY_JSON_QUICK_REFERENCE.md`** - Quick reference
- **`CONTEXT_ARRAY_DEBUGGING_GUIDE.md`** - Debugging help
- **`CONTEXT_ARRAY_PRACTICAL_EXAMPLES.md`** - Real examples

---

## Summary

| Item | Expected Format | Example |
|------|-----------------|---------|
| **ContextArrayJson** | Valid JSON string | `{"Year":"2025"}` |
| **Variable Reference** | Double braces | `{{Year}}` |
| **Location** | Dataset SystemPrompt, ReportFilename, EmailSubject, EmailBody | Template text |
| **Case Sensitive** | Yes | `{{Year}}` ? `{{year}}` |
| **All Values** | Strings | `"2025"` not `2025` |

---

**Your context array should now merge correctly!** ?
