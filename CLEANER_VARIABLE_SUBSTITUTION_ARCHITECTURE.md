# Cleaner Variable Substitution Architecture

## Problem with Previous Approach

The previous implementation had Claude seeing the actual context values in the DATA section, which could confuse it about whether to substitute variables or just include raw data.

## New Cleaner Architecture

### Core Principle
**C# handles ALL variable substitution. Claude only generates the HTML structure.**

### Data Flow

```
User Uploads CSV + Context
        ?
???????????????????????????????????????????????
?  Step 1: Merge Context into System Prompt  ?
?  (C# substitutes {{Region}}, {{Store}} etc) ?
???????????????????????????????????????????????
?  Example:                                    ?
?  Before: "Report for {{Region}}"            ?
?  After:  "Report for Northeast"             ?
???????????????????????????????????????????????
        ?
???????????????????????????????????????????????
?  Step 2: Build Data Context                 ?
?  (CSV data ONLY - NO context variables)    ?
???????????????????????????????????????????????
?  Only includes JSON of CSV records          ?
?  Does NOT include Region, Store, etc.      ?
???????????????????????????????????????????????
        ?
???????????????????????????????????????????????
?  Step 3: Send to Claude                     ?
?  (Already substituted system prompt)        ?
???????????????????????????????????????????????
?  Claude receives:                            ?
?  - System prompt with real values           ?
?  - CSV data                                  ?
?  - Header/footer formatting requirements   ?
?  - Instructions to output template vars    ?
???????????????????????????????????????????????
        ?
???????????????????????????????????????????????
?  Step 4: Claude Generates HTML              ?
?  (Outputs template vars as instructed)     ?
???????????????????????????????????????????????
?  Example output:                             ?
?  <h1>Report for {{Region}} Store {{Store}}</h1>
?  (In header, footer, body, etc.)            ?
???????????????????????????????????????????????
        ?
PER-STEP BREAK: HTML with template vars
        ?
????????????????????????????????????????????????????
?  Step 5: C# Substitutes Variables in HTML       ?
?  (Primary substitution location)                ?
????????????????????????????????????????????????????
?  Method: WrapReportWithHeaderAndFooter()        ?
?  Replaces ALL {{variable}} placeholders         ?
?  with actual values from context array         ?
?                                                 ?
?  Before: <h1>Report for {{Region}} Store {{Store}}</h1>
?  After:  <h1>Report for Northeast Store ABC Windows</h1>
????????????????????????????????????????????????????
        ?
???????????????????????????????????????????????
?  Step 6: Convert HTML to PDF                ?
?  (With all variables already substituted)   ?
???????????????????????????????????????????????
        ?
        PDF with actual values
```

## Where Each Type of Substitution Happens

### 1. System Prompt Substitution
**Method:** `MergeContextIntoPrompt()`
**When:** Step 2 of `GenerateReportAsync()`
**Purpose:** Claude sees the real system prompt with actual values

```csharp
// INPUT (from Dataset)
var systemPrompt = "Generate a report for {{Region}} focusing on {{Store}}";

// OUTPUT (sent to Claude)
"Generate a report for Northeast focusing on ABC Windows"
```

### 2. HTML Variable Substitution
**Method:** `WrapReportWithHeaderAndFooter()`
**When:** Step 5 of `GenerateReportAsync()`
**Purpose:** Replace any template variables that appear in Claude's output

```csharp
// INPUT (from Claude)
var htmlReport = @"<h1>Report for {{Region}}</h1>
                   <p>Store: {{Store}}</p>
                   <div>...content...</div>";

// OUTPUT (ready for PDF)
"<h1>Report for Northeast</h1>
 <p>Store: ABC Windows</p>
 <div>...content...</div>"
```

## How It Works: Complete Example

### Input
```json
{
  "csvData": "Source,Appts,Revenue\nInternet,392,1095031.92\n...",
  "contextArray": {
    "Region": "Mid-Atlantic",
    "Store": "Window World",
    "Year": "2024"
  }
}
```

### Dataset Configuration
```
SystemPrompt: "Analyze sales data for {{Region}} - {{Store}} in {{Year}}"
ReportHeader: "Sales Report {{Year}} - {{Region}}"
ReportFooter: "Generated for {{Store}}"
```

### Processing

**Step 1: System Prompt Substitution (C#)**
```
Input:  "Analyze sales data for {{Region}} - {{Store}} in {{Year}}"
Output: "Analyze sales data for Mid-Atlantic - Window World in 2024"
? This is what Claude sees in the prompt
```

**Step 2: Build CSV Data Context (C#)**
```
? Note: This ONLY includes CSV data, no context variables
{
  "=== CSV DATA ===",
  "Total Records: 5",
  [...CSV as JSON...]
}
```

**Step 3: Send to Claude**
```
Claude receives:
- System prompt: "Analyze sales data for Mid-Atlantic - Window World in 2024"
- CSV data: [...JSON records...]
- Header requirement: "Use template syntax: {{Region}}, {{Store}}, {{Year}}"
- Instructions: "Output template variables as-is, don't substitute them"
```

**Step 4: Claude Generates HTML**
```html
<!DOCTYPE html>
<html>
<head>
  <style>
    @page { margin-top: 1.2in; }
  </style>
</head>
<body>
  <div style="position: absolute; top: -1.1in;">
    Sales Report {{Year}} - {{Region}}
  </div>
  <h1>Sales Analysis for {{Store}}</h1>
  <p>Report for {{Region}} region</p>
  <table>...</table>
  <div style="position: absolute; bottom: -1.1in;">
    Generated for {{Store}}
  </div>
</body>
</html>
```

**Step 5: C# Substitutes Template Variables**
```html
<!DOCTYPE html>
<html>
<head>
  <style>
    @page { margin-top: 1.2in; }
  </style>
</head>
<body>
  <div style="position: absolute; top: -1.1in;">
    Sales Report 2024 - Mid-Atlantic
  </div>
  <h1>Sales Analysis for Window World</h1>
  <p>Report for Mid-Atlantic region</p>
  <table>...</table>
  <div style="position: absolute; bottom: -1.1in;">
    Generated for Window World
  </div>
</body>
</html>
```

**Step 6: Convert to PDF**
- PDF contains: "Sales Report 2024 - Mid-Atlantic"
- PDF header shows: "Sales Report 2024 - Mid-Atlantic"
- PDF footer shows: "Generated for Window World"

## Code Organization

### MergeContextIntoPrompt()
**Responsibility:** Substitute variables in system prompt
**Called:** Early in pipeline (step 2)
**Input:** System prompt + context array
**Output:** System prompt with variables replaced

```csharp
// Replaces {{Region}} ? "Mid-Atlantic" in the prompt text
```

### BuildDataContext()
**Responsibility:** Build CSV data for Claude
**Called:** After system prompt substitution (step 3)
**Input:** CSV records + context array
**Output:** CSV data as JSON (context NOT included)

```csharp
// NOW: Only CSV data
// BEFORE: CSV data + context variables
// Change: Removed context variables from here
```

### GenerateHtmlReportAsync()
**Responsibility:** Call Claude API
**Input:** Merged system prompt + CSV data context
**Special handling:** 
- Claude receives clear instruction to output template variables as-is
- Claude doesn't see raw context values
- No confusion about substitution

```csharp
"If the system prompt contains template variables like {{Region}}, 
 {{Store}}, etc., output them as-is in the HTML"
```

### WrapReportWithHeaderAndFooter()
**Responsibility:** Final variable substitution
**Called:** After Claude returns HTML (step 5)
**Input:** Claude's HTML + context array
**Output:** HTML with all variables replaced

```csharp
// PRIMARY SUBSTITUTION LOCATION
// Replaces ALL {{variable}} occurrences
// Works on header, footer, and body
```

## Benefits of This Architecture

### 1. **Clarity**
- Claude's job: Generate HTML structure and styling
- C#'s job: Handle all variable substitution
- No ambiguity about who does what

### 2. **Consistency**
- All variables replaced in one place: `WrapReportWithHeaderAndFooter()`
- Same substitution logic for headers, footers, and body
- No partial substitution scenarios

### 3. **Reliability**
- Claude doesn't try to figure out values
- Claude doesn't see raw context data that might confuse it
- C# replacement is deterministic and predictable

### 4. **Maintainability**
- If substitution needs to change, one method to update
- Debug logs show exactly what got substituted
- Clear separation of concerns

### 5. **Extensibility**
- Easy to add custom variable formats (e.g., `[Region]`, `$Region`)
- Easy to add case-sensitive/insensitive handling
- Easy to add escaping for special characters

## Debug Output Example

```
[INFO] Step 2: Merging context into system prompt...
[DEBUG] Replaced template variable Region
[DEBUG] Replaced template variable Store
[DEBUG] Replaced template variable Year
[INFO] System prompt merged with 3 context variables

[INFO] Step 3: Preparing data context for AI...
[INFO] Parsed 5 records from CSV

[INFO] Step 4: Calling AI to generate HTML report...
[INFO] Calling AI with model: claude-haiku-4-5-20251001
[INFO] AI generated HTML report (4250 bytes)
[INFO] HTML contains template variables - C# will substitute actual values

[INFO] Step 5: Wrapping report with header and footer...
[INFO] Performing final variable substitution on generated HTML...
[INFO] Substituting 3 context variables into HTML...
[INFO] Substituted 'Region' = 'Mid-Atlantic' (4 occurrences)
[INFO] Substituted 'Store' = 'Window World' (3 occurrences)
[INFO] Substituted 'Year' = '2024' (2 occurrences)
[INFO] Variable substitution complete

[INFO] Step 5b: Converting HTML to PDF...
[INFO] PDF generated successfully (125000 bytes)
```

## Testing Checklist

- [ ] System prompt variables are substituted BEFORE sending to Claude
- [ ] CSV data context does NOT include raw context variables
- [ ] Claude receives explicit instruction to output template vars as-is
- [ ] Claude's HTML contains `{{Region}}`, `{{Store}}`, etc.
- [ ] `WrapReportWithHeaderAndFooter()` replaces all variables correctly
- [ ] Headers show substituted values in final PDF
- [ ] Footers show substituted values in final PDF
- [ ] Body text shows substituted values in final PDF
- [ ] No `{{variable}}` placeholders remain in final PDF

## Summary

This cleaner architecture:
1. **Substitutes system prompt variables early** (step 2)
2. **Keeps CSV data clean** (no context variables)
3. **Instructs Claude clearly** (output template vars as-is)
4. **Performs final substitution in C#** (step 5)
5. **Results in PDF with all real values** (no placeholders)

The key insight: **Let Claude focus on HTML generation, let C# focus on variable substitution.**
