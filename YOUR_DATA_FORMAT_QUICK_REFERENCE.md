# ? Your Data Format - Quick Reference

## Your Exact Data Structure

**What you want to send:**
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

**How to use in Swagger:**

1. Open Swagger at `http://localhost:44301/swagger`
2. Find: `POST /api/reports/generate`
3. Fill in:
   - **datasetId:** Your dataset GUID
   - **csvFile:** Upload your CSV
   - **ContextArrayJson:** Paste the JSON above

---

## What Gets Created

Your JSON gets flattened to:

```
CurrentYear = "Jan-May 2026"
PreviousYear = "Jan-May 2025"
Store = "Window World of the Carolinas"
Region = "Mid-Atlantic"
```

---

## Use in Your Dataset

### In SystemPrompt:
```
Generate a sales comparison report for {{Store}} in the {{Region}} region.

Compare {{CurrentYear}} performance against {{PreviousYear}}.

Store: {{Store}}
Region: {{Region}}
Current Period: {{CurrentYear}}
Previous Period: {{PreviousYear}}
```

### In ReportFilename:
```
Sales_Comparison_{{Store}}_{{CurrentYear}}
```

### In EmailSubject:
```
{{Store}} Performance Report - {{CurrentYear}} vs {{PreviousYear}}
```

### In EmailBody:
```
Hello,

Please find your performance report for {{Store}}.

Location: {{Region}}
Analysis Period: {{CurrentYear}}
Comparison Period: {{PreviousYear}}

Best regards,
Report System
```

---

## Expected Result

**Report Filename:**
```
Sales_Comparison_Window World of the Carolinas_Jan-May 2026_timestamp.pdf
```

**Email Subject:**
```
Window World of the Carolinas Performance Report - Jan-May 2026 vs Jan-May 2025
```

**Report Content (from AI):**
```
"Generate a sales comparison report for Window World of the Carolinas in the Mid-Atlantic region.

Compare Jan-May 2026 performance against Jan-May 2025.

Store: Window World of the Carolinas
Region: Mid-Atlantic
Current Period: Jan-May 2026
Previous Period: Jan-May 2025"
```

---

## Copy-Paste Your JSON

Use this exact format in Swagger's ContextArrayJson field:

```json
[{"CurrentYear":"Jan-May 2026","PreviousYear":"Jan-May 2025","Store":"Window World of the Carolinas"},{"Region":"Mid-Atlantic"}]
```

Or formatted:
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

Both work! Use whichever is easier.

---

## Verify It Works

After sending, check logs for:
```
INFO: GenerateReport: Final context has 4 variables
```

This confirms all 4 variables were parsed:
- CurrentYear
- PreviousYear
- Store
- Region

---

## Template Variable Names

Use these in your Dataset templates:

```
{{CurrentYear}}
{{PreviousYear}}
{{Store}}
{{Region}}
```

---

**Your data format now works!** ?
