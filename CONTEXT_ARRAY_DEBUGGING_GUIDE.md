# ?? Debugging Guide: Context Array Not Merging

## Checklist: Why Isn't My Context Being Merged?

### Step 1: Verify JSON Format

**Is your JSON valid?**

```
? {"Year":"2025",}           (trailing comma)
? {Year:"2025"}              (missing quotes)
? {"Year":2025}              (value not quoted)
? {"Year": "2025"            (missing closing brace)

? {"Year":"2025"}
? {"Year":"2025","Month":"June"}
```

**Test:** https://jsonlint.com/

---

### Step 2: Verify Variable Names Match Exactly (Case-Sensitive)

**Create a Test Matrix:**

```
Dataset Template:                  JSON You're Sending:
-----------------                 --------------------
{{Year}}                          {"Year":"2025"}        ? MATCHES
{{year}}                          {"Year":"2025"}        ? DOESN'T MATCH
{{Year }}                         {"Year":"2025"}        ? EXTRA SPACE
{{Department}}                    {"Dept":"Sales"}       ? DIFFERENT NAME
```

**Check your Dataset's SystemPrompt, ReportFilename, EmailBody, EmailSubject**

Each `{{VariableName}}` must exactly match a key in your JSON.

---

### Step 3: Is Context Being Sent?

**In Swagger, check if ContextArrayJson field has content:**

```
? ContextArrayJson populated: {"Year":"2025"}
? ContextArrayJson empty: ""
? ContextArrayJson null: (no value)
```

**In code, verify:**
```csharp
if (string.IsNullOrWhiteSpace(request.ContextArrayJson))
{
    // Context wasn't sent
}
```

---

### Step 4: Check the Logs

#### Log 1: Context Parsing
```
? INFO: GenerateReport: Parsed 2 context variables
? INFO: GenerateReport: Parsed 0 context variables
```

**If 0, context wasn't parsed. Check JSON format.**

#### Log 2: Prompt Merging
```
? INFO: System prompt merged with 2 context variables
? INFO: System prompt merged with 0 context variables
```

**If 0, templates don't have {{Variable}} placeholders.**

#### Log 3: AI Model Call
```
? INFO: Step 4: Calling AI to generate HTML report...
INFO: Calling AI with model: claude-haiku-4-5-20251001
```

**AI is being called. Context is in the prompt.**

---

### Step 5: Verify Dataset Configuration

**In your Dataset, check each field:**

#### SystemPrompt Field
```
Should contain: {{VariableName}} placeholders
Example: "Generate a report for {{Year}} in {{Department}}"

If missing: Variables won't be used
```

#### ReportFilename Field
```
Should contain: {{VariableName}} placeholders  
Example: "Report_{{Year}}_{{Month}}"

If missing: Filename won't use context
```

#### EmailSubject Field
```
Should contain: {{VariableName}} placeholders
Example: "{{Year}} Report - {{Department}}"

If missing: Subject won't use context
```

#### EmailBody Field
```
Should contain: {{VariableName}} placeholders
Example: "Please see the {{Year}} {{Month}} report"

If missing: Email won't use context
```

---

## Debugging Flow Chart

```
Does generation work?
?
?? NO ? Check Logs for errors
?        (AI API, Blob Storage, Email)
?
?? YES ? Is context merged in final report?
          ?
          ?? NO ? Check these...
          ?        ?
          ?        ?? Is ContextArrayJson sent?
          ?        ?  If NO ? Add it to request
          ?        ?  If YES ? Continue...
          ?        ?
          ?        ?? Is JSON valid?
          ?        ?  If NO ? Fix format
          ?        ?  If YES ? Continue...
          ?        ?
          ?        ?? Do variable names match?
          ?        ?  If NO ? Fix names (case-sensitive!)
          ?        ?  If YES ? Continue...
          ?        ?
          ?        ?? Does Dataset template have {{Variables}}?
          ?           If NO ? Add to SystemPrompt, etc.
          ?           If YES ? Check logs more carefully
          ?
          ?? YES ? Context is working! ?
```

---

## Example Test Case

### Setup

**1. Create Dataset with:**
```
SystemPrompt:
"Generate sales data analysis for {{Year}}.
Focus on {{Department}} performance.
Analysis period: {{Month}}."

ReportFilename: "Sales_{{Year}}_{{Month}}"
EmailSubject: "{{Year}} {{Month}} Report - {{Department}}"
```

**2. Prepare CSV:**
```csv
Product,Sales
Widget,5000
Gadget,3000
```

**3. Send Request with:**
```json
{"Year":"2025","Department":"Sales","Month":"June"}
```

### Expected Results

**In Logs:**
```
? Parsed 3 context variables
? System prompt merged with 3 context variables
? Calling AI with model: ...
```

**In Generated PDF Filename:**
```
Sales_2025_June_20250624_143022.pdf
```

**In Email Subject:**
```
2025 June Report - Sales
```

**In AI Report Content:**
```
"Generate sales data analysis for 2025.
Focus on Sales performance.
Analysis period: June."
```

---

## Variable Substitution in Code

### Where It Happens

```csharp
// 1. MergeContextIntoPrompt() - System prompt
var mergedSystemPrompt = MergeContextIntoPrompt(dataset.SystemPrompt, contextArray);

// 2. BuildDataContext() - AI context
var dataContext = BuildDataContext(csvRecords, contextArray);

// 3. EmailReportAsync() - Email body and filename
// Email body:
foreach (var kvp in contextArray)
{
    emailBody = emailBody.Replace($"{{{{{kvp.Key}}}}}", kvp.Value ?? string.Empty);
}

// Filename:
foreach (var kvp in contextArray)
{
    pdfFileName = pdfFileName.Replace($"{{{{{kvp.Key}}}}}", kvp.Value ?? string.Empty);
}
```

### The Replace Pattern

```csharp
// Input:   {{Year}}
// Replace: {{{{{kvp.Key}}}}}  (This is {{Year}} with extra braces)
// With:    2025
// Output:  2025
```

---

## Manual Testing Approach

### Test 1: Minimal Context

**Send:**
```json
{"Year":"2025"}
```

**Dataset SystemPrompt:**
```
Report Year: {{Year}}
```

**Expected:** Report mentions "Report Year: 2025"

### Test 2: Multiple Variables

**Send:**
```json
{"Year":"2025","Month":"June"}
```

**Dataset SystemPrompt:**
```
{{Month}} {{Year}} Analysis
```

**Expected:** Report mentions "June 2025 Analysis"

### Test 3: Special Characters

**Send:**
```json
{"CompanyName":"Smith & Co.","Manager":"John O'Brien"}
```

**Dataset SystemPrompt:**
```
Analysis for {{CompanyName}} prepared by {{Manager}}
```

**Expected:** Report mentions "Analysis for Smith & Co. prepared by John O'Brien"

---

## Common Issues & Solutions

### Issue 1: "Parsed 0 context variables"

**Cause:** JSON not being parsed  
**Check:**
- Is ContextArrayJson field populated?
- Is JSON valid? (Test on jsonlint.com)
- No syntax errors?

**Fix:** Validate and resend JSON

---

### Issue 2: "System prompt merged with 0 context variables"

**Cause:** Template has no {{Variables}}  
**Check:**
- Does SystemPrompt have {{VariableName}}?
- Is the variable name spelled correctly?
- Is the case correct? ({{Year}} not {{year}})

**Fix:** Add {{Variables}} to Dataset template

---

### Issue 3: {{Variables}} Still in Final Report

**Cause:** Variable names don't match  
**Check:**
- JSON has: {"Year":"2025"}
- Template has: {{Year}}
- Are they exactly the same?

**Fix:** Make names match exactly (case-sensitive)

---

### Issue 4: JSON Parsing Error in Logs

**Cause:** Invalid JSON format  
**Example Error:**
```
Failed to parse contextArray JSON: The JSON value could not be converted...
```

**Check:** Validate JSON format
- All keys quoted: `"Year"` not `Year`
- All values quoted: `"2025"` not `2025`
- Proper braces: `{ }` not `[ ]`

**Fix:** Use valid JSON format

---

## Enable Debug Logging

### In appsettings.json

```json
"Logging": {
  "LogLevel": {
    "vectorapp.Configuration.Agents.ReportAgentExecutor": "Debug",
    "vectorapp.Web.Host.Controllers.ReportsController": "Debug"
  }
}
```

### Watch Console for Debug Messages

```
DEBUG: Processing context array: {"Year":"2025","Month":"June"}
DEBUG: Merged prompt with variables: [Year, Month]
DEBUG: Substituting {{Year}} with 2025
DEBUG: Substituting {{Month}} with June
```

---

## Success Indicators

```
? Logs show "System prompt merged with X context variables" (X > 0)
? PDF filename contains context values
? Email subject has substituted variables
? Generated report mentions context-specific information
? All {{Variables}} are gone from output
```

---

## Summary

| Check | Expected | If Wrong |
|-------|----------|----------|
| JSON Valid | Passes jsonlint.com | Fix syntax |
| Variables Sent | ContextArrayJson has content | Add to request |
| Names Match | {{Year}} = "Year" key | Fix spelling/case |
| Templates Have Vars | {{Variable}} in SystemPrompt | Add to template |
| Logs Show Success | "merged with 2+" | Check above |

---

**Your context should now merge!** ?
