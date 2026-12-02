# Before/After: Variable Substitution Architecture

## What Changed

### BEFORE (Old Approach)
```
User Context: {"Region": "Northeast", "Store": "ABC"}
        ?
Claude sees in DATA section:
  "=== REPORT CONTEXT ===
   Region: Northeast
   Store: ABC
   === END REPORT CONTEXT ==="
        ?
Claude told: "Replace {{Region}} with actual values"
        ?
Claude tries to substitute (gets confused)
        ?
HTML might have partial substitution
        ?
C# does additional substitution (duplicated effort)
        ?
Inconsistent results
```

### AFTER (New Approach)
```
User Context: {"Region": "Northeast", "Store": "ABC"}
        ?
C# substitutes system prompt:
  "Analyze {{Region}}" ? "Analyze Northeast"
        ?
Data context = CSV only (NO context variables shown)
        ?
Claude receives:
  - System prompt: "Analyze Northeast"
  - CSV data (as JSON)
  - Clear instruction: "Output {{Region}}, {{Store}} as-is"
        ?
Claude generates HTML with template vars:
  "<h1>Report for {{Region}} Store {{Store}}</h1>"
        ?
C# substitutes HTML:
  "<h1>Report for Northeast Store ABC</h1>"
        ?
Consistent, predictable results
```

## Key Differences

| Aspect | BEFORE | AFTER |
|--------|--------|-------|
| **Claude sees context?** | Yes (in DATA) | No (only system prompt) |
| **Claude tries to substitute?** | Yes (told to) | No (told to output as-is) |
| **System prompt substitution** | No | Yes (C# does it first) |
| **HTML substitution** | Yes (after Claude) | Yes (final step, only place) |
| **Consistency** | Medium (two places) | High (one place) |
| **Clarity** | Confusing (who does what?) | Clear (C# handles vars) |

## Method Changes

### BuildDataContext()

**BEFORE:**
```csharp
// Included context variables in the data section
if (contextArray != null && contextArray.Count > 0)
{
    sb.AppendLine("=== REPORT CONTEXT ===");
    foreach (var kvp in contextArray)
        sb.AppendLine($"{kvp.Key}: {kvp.Value}");  // ? Raw values visible to Claude
    sb.AppendLine("=== END REPORT CONTEXT ===");
}
```

**AFTER:**
```csharp
// ONLY CSV data, NO context variables
sb.AppendLine("=== CSV DATA ===");
sb.AppendLine($"Total Records: {csvRecords.Count}");
// Convert to JSON for AI
var json = JsonSerializer.Serialize(csvRecords, ...);
sb.AppendLine(json);  // ? Only CSV data, clean separation
```

### GenerateHtmlReportAsync()

**BEFORE:**
```csharp
// Asked Claude to substitute variables
"Replace ALL template variables like {{Region}}, {{Store}}, 
 etc. with actual values from the DATA section"
```

**AFTER:**
```csharp
// Asks Claude to output template variables as-is
"If the system prompt contains template variables like {{Region}}, 
 {{Store}}, etc., output them as-is in the HTML.
 Do NOT try to substitute variables - variable substitution 
 will be handled by our C# code after you generate the HTML."
```

### WrapReportWithHeaderAndFooter()

**BEFORE:**
```csharp
// Secondary substitution location
// Only if Claude left placeholders
Logger.Info($"Attempting to substitute {contextArray.Count} context variables...");
```

**AFTER:**
```csharp
// PRIMARY substitution location
// All {{variable}} placeholders replaced here
Logger.Info($"Performing final variable substitution on generated HTML...");
Logger.Info($"Substituting {contextArray.Count} context variables into HTML...");
// Shows exactly how many occurrences replaced
Logger.Info($"Substituted '{kvp.Key}' = '{kvp.Value}' ({count1 + count2} occurrences)");
```

## Processing Steps

### BEFORE (Mixed Responsibility)
1. Parse CSV
2. Merge context into system prompt (but incomplete)
3. Build data context with raw values
4. Send to Claude
5. Claude tries to substitute (or doesn't)
6. C# does substitution (again)
7. Convert to PDF

### AFTER (Clear Separation)
1. Parse CSV
2. ? **Merge context into system prompt** (C# responsibility)
3. ? Build data context with ONLY CSV (clean separation)
4. Send to Claude (receives pre-substituted prompt)
5. Claude generates HTML with template vars (as instructed)
6. ? **C# substitutes HTML** (C# responsibility - only place)
7. Convert to PDF

## Example: Region & Store Substitution

### Context Provided
```json
{
  "Region": "Mid-Atlantic",
  "Store": "Window World",
  "Year": "2024"
}
```

### Dataset Configuration
```
SystemPrompt: "Analyze sales for {{Region}}: {{Store}}"
ReportHeader: "{{Year}} Report - {{Region}}"
ReportFooter: "{{Store}} - All Rights Reserved"
```

### Processing with NEW Architecture

**Step 2: System Prompt Substitution (C#)**
```
Input:    "Analyze sales for {{Region}}: {{Store}}"
? (C# replaces with actual values)
Output:   "Analyze sales for Mid-Atlantic: Window World"
          ? Claude sees THIS (not the template)
```

**Step 3: Data Context (C#)**
```
(No context variables included)
Only: [CSV records as JSON]
Claude doesn't see "Region: Mid-Atlantic"
Claude doesn't see "Store: Window World"
```

**Step 4: Claude Generates HTML**
```
Claude receives:
- Prompt: "Analyze sales for Mid-Atlantic: Window World"
- CSV data: [records...]
- Instruction: "Output {{Region}}, {{Store}} as-is"

Claude outputs:
<html>
  <div>{{Year}} Report - {{Region}}</div>
  <h1>Sales Report for {{Store}}</h1>
  <div>{{Store}} - All Rights Reserved</div>
</html>
```

**Step 5: C# Substitutes HTML**
```
Before: {{Year}} Report - {{Region}}
After:  2024 Report - Mid-Atlantic

Before: Sales Report for {{Store}}
After:  Sales Report for Window World

Before: {{Store}} - All Rights Reserved
After:  Window World - All Rights Reserved
```

**Final PDF**
```
Header:  "2024 Report - Mid-Atlantic"
Body:    "Sales Report for Window World"
Footer:  "Window World - All Rights Reserved"
```

## Debug Output Comparison

### BEFORE
```
[INFO] Step 2: Merging context into system prompt...
[INFO] Parsed ContextArrayJson: 3 context variables
[INFO] Step 3: Preparing data context for AI...
[INFO] Step 4: Calling AI to generate HTML report...
[INFO] Step 5: Wrapping report with header and footer...
[INFO] Attempting to substitute 3 context variables into final HTML...
[DEBUG] Substituted variable: Region = Mid-Atlantic
[DEBUG] Substituted variable: Store = Window World
```

### AFTER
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
```

## Why This Is Better

### 1. No Confusion for Claude
- Claude doesn't see context data mixed with instructions
- Claude has one clear job: generate HTML with template variables
- Less chance of Claude trying to be too clever

### 2. Guaranteed Consistency
- All variable substitution happens in one place
- All headers/footers/body processed the same way
- No possibility of partial substitution

### 3. Easier to Debug
- See exactly which variables were replaced
- See exactly how many times each variable appears
- Clear separation of system prompt setup vs. HTML generation

### 4. More Maintainable
- If you need to change variable format (e.g., `[Region]` instead of `{{Region}}`), change one method
- If you need to add escaping, change one method
- If you need to add new variable types, change one method

### 5. Truly Separation of Concerns
- **Claude's job**: Generate professional HTML/CSS
- **C#'s job**: Substitute variables before and after
- No overlap, no confusion

## Migration Notes

The changes are internal implementation changes that don't affect:
- ? The API endpoint (same)
- ? The context array format (same)
- ? The Dataset configuration (same)
- ? The final PDF output (should be identical or better)

They DO improve:
- ? Code clarity
- ? Debug traceability
- ? Variable substitution reliability
- ? Header/footer consistency
- ? Future maintainability

## Build Status
? Code compiles successfully
? No breaking changes to public APIs
? Ready for deployment
