# ?? Context Array JSON - Documentation Index

## Your Question
> When generating a report, the context array doesn't seem to be getting merged. What should the input of the contextArrayJson be?

## Quick Answer

**ContextArrayJson should be a valid JSON string with key-value pairs:**

```json
{"Year":"2025","Month":"June","Department":"Sales"}
```

**Rules:**
1. ? Valid JSON format: `{"Key":"Value"}`
2. ? Variable names must match template exactly (case-sensitive)
3. ? All values must be strings with quotes
4. ? Referenced in templates as `{{Key}}`

---

## Documentation Files

### ?? Start Here
- **`CONTEXT_ARRAY_COMPLETE_ANSWER.md`** - Direct answer to your question
- **`CONTEXT_ARRAY_VISUAL_SUMMARY.md`** - Visual flow diagrams
- **`CONTEXT_ARRAY_JSON_QUICK_REFERENCE.md`** - Copy-paste examples

### ?? Comprehensive Guides
- **`CONTEXT_ARRAY_JSON_FORMAT_COMPLETE_GUIDE.md`** - Full guide with all rules
- **`CONTEXT_ARRAY_PRACTICAL_EXAMPLES.md`** - Real-world examples
- **`CONTEXT_ARRAY_DEBUGGING_GUIDE.md`** - Troubleshooting help

---

## The Format (TL;DR)

### What You Send
```json
{"Year":"2025","Month":"June"}
```

### Where It's Used
```
Dataset.SystemPrompt:   "Report for {{Year}} in {{Month}}"
Dataset.ReportFilename: "Report_{{Year}}_{{Month}}"
Dataset.EmailSubject:   "{{Year}} {{Month}} Report"
Dataset.EmailBody:      "See {{Year}} {{Month}} report"
```

### What Happens
```
{{Year}}   ? Replaced with "2025"
{{Month}}  ? Replaced with "June"
```

### Result
```
SystemPrompt becomes:   "Report for 2025 in June"
Filename becomes:       "Report_2025_June_timestamp.pdf"
Subject becomes:        "2025 June Report"
Body becomes:           "See 2025 June report"
```

---

## Common Issues

| Issue | Solution |
|-------|----------|
| JSON not valid | Validate on jsonlint.com |
| Variables not merged | Check case matches: `{{Year}}` = `"Year"` key |
| No context sent | Populate ContextArrayJson field |
| Template has no variables | Add `{{Variable}}` to SystemPrompt |
| Logs show "0 merged" | Check template has `{{Variables}}` |

---

## Examples Quick Reference

### Annual Report
```json
{"Year":"2025"}
```
**Template:** `"{{Year}} Annual Report"`

### Quarterly Report
```json
{"Quarter":"Q2","Year":"2025"}
```
**Template:** `"{{Quarter}} {{Year}} Report"`

### Department Report
```json
{"Department":"Sales","Year":"2025","Manager":"John"}
```
**Template:** `"{{Department}} Report by {{Manager}}, {{Year}}"`

### Customer Report
```json
{"CustomerName":"Acme","Manager":"Sarah","Period":"June 2025"}
```
**Template:** `"Report for {{CustomerName}} - {{Manager}} - {{Period}}"`

---

## Data Flow

```
???????????????????????????
?  User sends in Swagger  ?
?  ContextArrayJson:      ?
?  {"Year":"2025"}        ?
???????????????????????????
           ?
           ?
???????????????????????????
?  ReportsController      ?
?  Parses JSON            ?
?  Creates Dictionary     ?
???????????????????????????
           ?
           ?
???????????????????????????
?  ReportAgentExecutor    ?
?  MergeContextIntoPrompt ?
?  Substitutes {{Vars}}   ?
???????????????????????????
           ?
           ?
???????????????????????????
?  Final Report           ?
?  All {{Vars}} replaced  ?
?  with context values    ?
?  ? Merged!             ?
???????????????????????????
```

---

## Files Included

### Answer Documents
1. `CONTEXT_ARRAY_COMPLETE_ANSWER.md` - Full answer
2. `CONTEXT_ARRAY_VISUAL_SUMMARY.md` - Visual guide
3. `CONTEXT_ARRAY_JSON_QUICK_REFERENCE.md` - Quick ref

### Learning Documents
4. `CONTEXT_ARRAY_JSON_FORMAT_COMPLETE_GUIDE.md` - Full guide
5. `CONTEXT_ARRAY_PRACTICAL_EXAMPLES.md` - Real examples
6. `CONTEXT_ARRAY_DEBUGGING_GUIDE.md` - Troubleshooting
7. `CONTEXT_ARRAY_DOCUMENTATION_INDEX.md` - This file

---

## Verification Checklist

When you test, verify:

```
? ContextArrayJson is populated with valid JSON
? Variable names in JSON match template exactly
? All values are strings (with quotes)
? Dataset template has {{Variables}}
? Logs show "System prompt merged with X variables"
? PDF filename contains context values
? Email subject has substituted values
? Generated report mentions context
```

---

## Testing Example

### 1. Create Dataset
```
SystemPrompt: "Generate {{Year}} report for {{Department}}"
ReportFilename: "Report_{{Year}}_{{Department}}"
EmailSubject: "{{Year}} {{Department}} Report"
```

### 2. Test in Swagger
```
datasetId: {your-guid}
csvFile: test.csv
ContextArrayJson: {"Year":"2025","Department":"Sales"}
```

### 3. Verify Results
- Check logs for "merged with 2 context variables"
- Check filename: `Report_2025_Sales_timestamp.pdf`
- Check email subject: `2025 Sales Report`
- Check report content mentions context

---

## Important Notes

### Valid JSON
```json
{"Year":"2025"}           ?
{"Year":"2025","Month":"June"}  ?
```

### Invalid JSON
```json
{Year:"2025"}             ? Keys not quoted
{"Year":2025}             ? Value not quoted
{Year:2025}               ? Both not quoted
{"Year":"2025",}          ? Trailing comma
```

### Case Matters
```
Dataset has: {{Year}}
? JSON: {"Year":"2025"}
? JSON: {"year":"2025"}
```

### All Values are Strings
```
? {"Year":"2025","Month":"6"}
? {"Year":2025,"Month":6}
```

---

## Recommended Reading Order

1. Start: `CONTEXT_ARRAY_VISUAL_SUMMARY.md`
2. Then: `CONTEXT_ARRAY_COMPLETE_ANSWER.md`
3. Test: `CONTEXT_ARRAY_JSON_QUICK_REFERENCE.md`
4. Examples: `CONTEXT_ARRAY_PRACTICAL_EXAMPLES.md`
5. Issues: `CONTEXT_ARRAY_DEBUGGING_GUIDE.md`
6. Full details: `CONTEXT_ARRAY_JSON_FORMAT_COMPLETE_GUIDE.md`

---

## Code Reference

### Controller Parsing
```csharp
// ReportsController.cs
var json = JsonSerializer.Deserialize<Dictionary<string, object>>(
    request.ContextArrayJson);

contextArray = json.ToDictionary(
    kvp => kvp.Key,
    kvp => kvp.Value?.ToString() ?? string.Empty
);
```

### Usage in Executor
```csharp
// ReportAgentExecutor.cs - MergeContextIntoPrompt()
foreach (var kvp in contextArray)
{
    result = result.Replace($"{{{{{kvp.Key}}}}}", kvp.Value ?? "");
}

// Result: {{Year}} becomes 2025, {{Month}} becomes June
```

---

## Summary

**Send ContextArrayJson as:**
```json
{"VariableName":"Value","AnotherVar":"AnotherValue"}
```

**Use in Dataset as:**
```
{{VariableName}} and {{AnotherVar}}
```

**Result:**
```
Value and AnotherValue
```

**Check:**
```
? Valid JSON
? Variable names match (case-sensitive)
? All values are strings
? Template has {{Variables}}
? Logs show "merged with X variables"
```

---

**Your context array will now merge!** ?
