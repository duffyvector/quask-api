# ?? Context Array JSON Format - Complete Guide

## The Problem

When generating a report, the `contextArrayJson` might not be merging correctly because:
1. **Format is wrong** - Not valid JSON
2. **Field names don't match** - Case-sensitive variable substitution
3. **Not being sent** - Omitted from the request
4. **String escaping issues** - Improper JSON escaping

---

## How Context Array Works

### Data Flow

```
User sends contextArrayJson
    ?
ReportsController parses JSON string
    ?
Converts to Dictionary<string, string>
    ?
Passed to ReportAgentExecutor
    ?
MergeContextIntoPrompt() replaces {{VariableName}}
    ?
BuildDataContext() includes variables in AI prompt
    ?
EmailReportAsync() substitutes in email body
    ?
Result: Personalized report with context ?
```

---

## Correct JSON Format

### Basic Format

```json
{
  "Year": "2025",
  "Month": "June",
  "Department": "Sales"
}
```

### In Swagger/API Call

**Important:** When sending via Swagger or API, escape the JSON properly:

```json
{
  "ContextArrayJson": "{\"Year\": \"2025\", \"Month\": \"June\", \"Department\": \"Sales\"}"
}
```

---

## Examples

### Example 1: Simple Annual Report

**JSON:**
```json
{
  "Year": "2025",
  "ReportType": "Annual"
}
```

**Usage in Dataset:**

**SystemPrompt:**
```
Generate an annual sales report for {{Year}}.
Report type: {{ReportType}}
```

**ReportFilename:**
```
Annual_Report_{{Year}}
```

**EmailSubject:**
```
{{Year}} Annual Report - {{ReportType}}
```

**Result:**
```
System Prompt: "Generate an annual sales report for 2025. Report type: Annual"
Filename: Annual_Report_2025_20250624_143022.pdf
Subject: 2025 Annual Report - Annual
```

---

### Example 2: Departmental Quarterly Report

**JSON:**
```json
{
  "Department": "Marketing",
  "Quarter": "Q2",
  "Year": "2025",
  "Manager": "John Smith"
}
```

**Usage in Dataset:**

**SystemPrompt:**
```
Generate a {{Quarter}} report for the {{Department}} department.
Year: {{Year}}
Manager: {{Manager}}
```

**ReportFilename:**
```
{{Department}}_Report_{{Year}}_{{Quarter}}
```

**EmailSubject:**
```
{{Department}} {{Quarter}} {{Year}} Report - Prepared by {{Manager}}
```

**Result:**
```
System Prompt: "Generate a Q2 report for the Marketing department. Year: 2025. Manager: John Smith"
Filename: Marketing_Report_2025_Q2_20250624_143022.pdf
Subject: Marketing Q2 2025 Report - Prepared by John Smith
```

---

### Example 3: Customer-Specific Report

**JSON:**
```json
{
  "CustomerName": "Acme Corp",
  "AccountManager": "Sarah Johnson",
  "ServiceLevel": "Premium",
  "ReportPeriod": "June 2025"
}
```

**Usage in Dataset:**

**SystemPrompt:**
```
Generate a performance report for {{CustomerName}}.
Account Manager: {{AccountManager}}
Service Level: {{ServiceLevel}}
Report Period: {{ReportPeriod}}
```

**ReportFilename:**
```
{{CustomerName}}_Performance_Report_{{ReportPeriod}}
```

**EmailBody:**
```
Hello {{AccountManager}},

Please find attached the {{ReportPeriod}} performance report for {{CustomerName}}.

This report includes analysis for our {{ServiceLevel}} service level.

Best regards,
Report System
```

**Result:**
```
System Prompt: "Generate a performance report for Acme Corp. Account Manager: Sarah Johnson. Service Level: Premium. Report Period: June 2025"
Filename: Acme Corp_Performance_Report_June 2025_20250624_143022.pdf
Email: Personalized with all variables substituted
```

---

## Key Rules

### 1. Variable Names are Case-Sensitive

```
? WRONG:
{{year}}        (lowercase)
{{YEAR}}        (uppercase)
{{Year }}       (extra space)

? RIGHT:
{{Year}}        (exact match to JSON key)
```

### 2. JSON Keys Must Match Variable Names

```
Dataset has: SystemPrompt = "Report for {{Department}}"
JSON has:    {"Department": "Sales"}    ? Works!
JSON has:    {"Dept": "Sales"}          ? Won't match!
```

### 3. All Values Must Be Strings

```
? CORRECT:
{
  "Year": "2025",
  "Month": "6"
}

? WRONG:
{
  "Year": 2025,
  "Month": 6
}
```

### 4. Special Characters Must Be Escaped

```
? CORRECT:
{
  "CompanyName": "Smith & Co.",
  "Address": "123 \"Main\" Street"
}

? WRONG:
{
  "CompanyName": "Smith & Co.",
  "Address": "123 "Main" Street"
}
```

---

## Testing in Swagger

### Step 1: Get Your Dataset ID

In admin panel, find your Report dataset and copy its GUID.

### Step 2: Prepare CSV File

Create a simple test CSV:
```csv
ProductName,Sales,Units
Widget A,5000,250
Widget B,3000,150
Widget C,7000,350
```

### Step 3: Use This in Swagger

**Fill in the form:**

1. **datasetId** (text input)
   ```
   550e8400-e29b-41d4-a716-446655440000
   ```

2. **csvFile** (file upload)
   - Click "Choose File"
   - Select your CSV file

3. **ContextArrayJson** (text input)
   ```
   {"Year":"2025","Month":"June","Department":"Sales"}
   ```

### Step 4: Click Execute

Watch the logs to verify context is being merged.

---

## Common Mistakes & Fixes

### Mistake 1: Missing JSON Escaping in Swagger

**? WRONG (as form field):**
```
{"Year": "2025"}
```

**? RIGHT (as form field):**
```
{"Year":"2025"}
```

### Mistake 2: Variable Name Doesn't Match

**? WRONG:**
```
Dataset has: {{Year}}
JSON has: {"year": "2025"}      (lowercase y)
Result: {{Year}} NOT substituted
```

**? RIGHT:**
```
Dataset has: {{Year}}
JSON has: {"Year": "2025"}      (matching case)
Result: 2025 substituted
```

### Mistake 3: Unescaped Quotes in JSON String

**? WRONG:**
```
ContextArrayJson: "{"Year": "2025"}"
```

**? RIGHT:**
```
ContextArrayJson: "{\"Year\": \"2025\"}"
```

### Mistake 4: Empty Context Array

**? WRONG:**
```
ContextArrayJson: ""
ContextArrayJson: null
ContextArrayJson: "{}"
Result: No variables to substitute
```

**? RIGHT:**
```
ContextArrayJson: "{\"Year\": \"2025\"}"
Result: {{Year}} gets replaced with 2025
```

---

## Debugging: How to Verify Context is Being Merged

### Check the Logs

When you generate a report, look for:

```
INFO: Parsing contextArray JSON: {"Year":"2025","Department":"Sales"}
INFO: System prompt merged with 2 context variables
INFO: Step 4: Calling AI to generate HTML report...
```

### Dataset Configuration

Verify in your Dataset:

1. **SystemPrompt** contains `{{VariableName}}`
   ```
   Example: "Generate a report for {{Year}} in the {{Department}} department"
   ```

2. **ReportFilename** (optional) contains `{{VariableName}}`
   ```
   Example: "Sales_Report_{{Year}}"
   ```

3. **EmailBody** (optional) contains `{{VariableName}}`
   ```
   Example: "Please see the {{Year}} report for {{Department}}"
   ```

---

## Full Example: Step-by-Step

### Setup

1. **Create Dataset:**
   ```
   Name: "Q2 Sales Report"
   AgentType: "Report"
   SystemPrompt: 
     "Generate a Q2 sales report for {{Department}}.
      Focus on {{FocusArea}}.
      Prepared for: {{ManagerName}}"
   
   ReportFilename: "Sales_Report_{{Year}}_Q2"
   EmailSubject: "{{Year}} Q2 Report - {{Department}}"
   EmailCC: "sales@company.com"
   ```

2. **Prepare CSV:**
   ```csv
   Date,Sales,Units,Territory
   2025-04-01,5000,100,North
   2025-04-02,6000,120,South
   2025-04-03,4500,90,East
   ```

3. **Generate Report with Context:**
   
   **In Swagger:**
   - datasetId: `{dataset-guid}`
   - csvFile: `select your CSV`
   - ContextArrayJson: `{"Department":"Sales","FocusArea":"Regional Performance","ManagerName":"John Smith","Year":"2025"}`

4. **Expected Results:**

   **In Logs:**
   ```
   INFO: Step 2: Merging context into system prompt...
   INFO: System prompt merged with 4 context variables
   INFO: Step 4: Calling AI to generate HTML report...
   ```

   **In Email Received:**
   ```
   Subject: 2025 Q2 Report - Sales
   Body: Please see the Q2 Sales Report...
   Attachment: Sales_Report_2025_Q2_20250624_143022.pdf
   ```

   **In AI-Generated Report:**
   ```
   "Generate a Q2 sales report for Sales.
    Focus on Regional Performance.
    Prepared for: John Smith"
   ```

---

## PowerShell Example

```powershell
$datasetId = "550e8400-e29b-41d4-a716-446655440000"
$csvPath = "C:\test\data.csv"

$contextJson = @{
    Year = "2025"
    Month = "June"
    Department = "Sales"
} | ConvertTo-Json

$form = @{
    DatasetId = $datasetId
    CsvFile = Get-Item $csvPath
    ContextArrayJson = $contextJson
}

$result = Invoke-RestMethod -Uri "http://localhost:44301/api/reports/generate" `
    -Method Post `
    -Form $form `
    -Headers @{Authorization = "Bearer <REDACTED>"}

Write-Host $result
```

---

## Curl Example

```bash
curl -X POST "http://localhost:44301/api/reports/generate" \
  -H "Authorization: Bearer <REDACTED>" \
  -F "datasetId=550e8400-e29b-41d4-a716-446655440000" \
  -F "csvFile=@test_data.csv" \
  -F "contextArrayJson={\"Year\":\"2025\",\"Month\":\"June\",\"Department\":\"Sales\"}"
```

---

## Summary Table

| Item | Format | Example |
|------|--------|---------|
| **JSON Format** | Key-value pairs | `{"Year":"2025","Dept":"Sales"}` |
| **Variable Reference** | Double braces | `{{Year}}` |
| **Case Sensitive** | Yes | `{{Year}}` ? `{{year}}` |
| **All Strings** | Yes | `"2025"` not `2025` |
| **Escape Quotes** | Yes in API | `{\"Year\":\"2025\"}` |
| **Used In** | SystemPrompt, EmailBody, ReportFilename, EmailSubject | Template substitution |

---

## Troubleshooting Checklist

```
? JSON is valid (use jsonlint.com to verify)
? All variable names match exactly (case-sensitive)
? All values are strings (with quotes)
? Variables are referenced as {{VariableName}}
? Dataset template contains {{VariableName}}
? No extra spaces: {{Year }} should be {{Year}}
? Quotes properly escaped when sending as string
? ContextArray is not empty/null
? Check logs for "merged with X context variables"
```

---

**Your context array will now merge correctly!** ?
