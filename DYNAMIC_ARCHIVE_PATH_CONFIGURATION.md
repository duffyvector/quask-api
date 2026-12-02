# ?? Dynamic Archive Path Configuration Guide

## Overview

The HTML archive system now supports fully configurable, dynamic paths using context variable substitution. This allows you to organize reports any way you need without code changes.

---

## What's New

### New Dataset Field
**`ArchivePathTemplate`** (String, max 500 chars)

Stores a template path with context variable placeholders that get substituted at runtime.

### Key Features
? **Dynamic**: Customize path organization per dataset
? **Flexible**: Use any context variables
? **Backward Compatible**: Defaults to standard structure if not configured
? **Extensible**: Add custom context variables as needed

---

## Template Format

### Basic Syntax
```
{{variableName}} or {{ variableName }}
```

### Examples of Templates

#### 1. Standard (Default)
```
aireports/{{franchiseNumber}}/{{reportName}}/{{year}}/{{month}}

Result: /aireports/F001/SalesReport/2025/06/
```

#### 2. Reverse Organization (by Date First)
```
reports/{{year}}/{{month}}/{{franchiseNumber}}/{{reportName}}

Result: /reports/2025/06/F001/SalesReport/
```

#### 3. Department-Based
```
archives/{{department}}/{{reportName}}/{{year}}/{{quarter}}

Result: /archives/Sales/SalesReport/2025/Q2/
```

#### 4. Quarterly Reports
```
reports/{{year}}/{{quarter}}/{{franchiseNumber}}

Result: /reports/2025/Q2/F001/
```

#### 5. Mixed Custom Variables
```
data/{{environment}}/{{reportName}}/{{year}}-{{month}}/{{franchiseNumber}}

Result: /data/production/SalesReport/2025-06/F001/
```

---

## Available Variables

### Auto-Generated (Always Available)
| Variable | Source | Format | Example |
|----------|--------|--------|---------|
| `{{year}}` | Current UTC year | YYYY | 2025 |
| `{{month}}` | Current UTC month | MM (01-12) | 06 |

### From Context (Passed in API Call)
| Variable | Source | Example |
|----------|--------|---------|
| `{{franchiseNumber}}` | contextArray["franchiseNumber"] | F001, F002, MASTER |
| `{{reportName}}` | contextArray["reportName"] | SalesReport, QuarterlyAnalysis |
| `{{quarter}}` | contextArray["quarter"] | Q1, Q2, Q3, Q4 |
| `{{department}}` | contextArray["department"] | Sales, Marketing, Operations |
| `{{environment}}` | contextArray["environment"] | production, staging, testing |
| Any custom variable | contextArray[key] | Any value you pass |

---

## Configuration

### In Dataset Setup

#### Option 1: Use Default (Recommended for Most Users)
```
Leave ArchivePathTemplate empty or NULL

Default: aireports/{{franchiseNumber}}/{{reportName}}/{{year}}/{{month}}
```

#### Option 2: Custom Path
```
ArchivePathTemplate: "reports/{{year}}/{{quarter}}/{{franchiseNumber}}/{{reportName}}"

OR

ArchivePathTemplate: "archives/{{department}}/{{reportName}}/{{environment}}"
```

### Setting in Code
```csharp
var dataset = new Dataset
{
    Name = "Sales Report",
    AgentType = "Report",
    ReportFilename = "SalesReport",
    ArchivePathTemplate = "reports/{{year}}/{{quarter}}/{{franchiseNumber}}", // ? Custom path
    EmailCC = "recipient@example.com"
};

await _datasetRepository.InsertAsync(dataset);
```

---

## API Usage

### JavaScript/Fetch
```javascript
const formData = new FormData();
formData.append('datasetId', 'your-dataset-id');
formData.append('csvFile', csvFileInput.files[0]);

// Context variables used in template substitution
formData.append('contextArrayJson', JSON.stringify({
  franchiseNumber: 'F001',
  reportName: 'SalesReport',
  quarter: 'Q2',
  department: 'Western Region',
  environment: 'production'
}));

const response = await fetch('/api/reports/generate', {
  method: 'POST',
  body: formData,
  headers: { 'Authorization': 'Bearer ' + token }
});
```

### cURL
```bash
curl -X POST http://localhost:21021/api/reports/generate \
  -H "Authorization: Bearer {token}" \
  -F "datasetId=550e8400-e29b-41d4-a716-446655440000" \
  -F "csvFile=@report.csv" \
  -F "contextArrayJson={\"franchiseNumber\":\"F001\",\"reportName\":\"SalesReport\",\"quarter\":\"Q2\",\"department\":\"Sales\"}"
```

---

## Path Substitution Examples

### Example 1: Standard Structure
```
Template: aireports/{{franchiseNumber}}/{{reportName}}/{{year}}/{{month}}
Context: {franchiseNumber: "F001", reportName: "SalesReport", year: "2025", month: "06"}
Result:  aireports/F001/SalesReport/2025/06/
File:    SalesReport-F001-2025-06.html
Full:    aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html
```

### Example 2: Date-First Organization
```
Template: reports/{{year}}/{{month}}/{{franchiseNumber}}/{{reportName}}
Context: {franchiseNumber: "F001", reportName: "SalesReport", year: "2025", month: "06"}
Result:  reports/2025/06/F001/SalesReport/
File:    SalesReport-F001-2025-06.html
Full:    reports/2025/06/F001/SalesReport/SalesReport-F001-2025-06.html
```

### Example 3: Department + Quarter
```
Template: archives/{{department}}/{{reportName}}/{{year}}/{{quarter}}
Context: {department: "Sales", reportName: "Analysis", year: "2025", quarter: "Q2"}
Result:  archives/Sales/Analysis/2025/Q2/
File:    Analysis-default-2025-Q2.html (note: no franchiseNumber, uses default)
Full:    archives/Sales/Analysis/2025/Q2/Analysis-default-2025-Q2.html
```

### Example 4: Custom Environment
```
Template: data/{{environment}}/{{reportName}}/{{franchiseNumber}}/{{year}}-{{month}}
Context: {environment: "production", reportName: "Sales", franchiseNumber: "F001", year: "2025", month: "06"}
Result:  data/production/Sales/F001/2025-06/
File:    Sales-F001-2025-06.html
Full:    data/production/Sales/F001/2025-06/Sales-F001-2025-06.html
```

---

## Use Cases

### Use Case 1: Multi-Franchise Organization (Default)
```
Dataset Config:
  ArchivePathTemplate: (empty - uses default)

Structure:
  /aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html
  /aireports/F002/SalesReport/2025/06/SalesReport-F002-2025-06.html
  /aireports/F003/SalesReport/2025/06/SalesReport-F003-2025-06.html

Best for: Multiple franchises, same reports
```

### Use Case 2: Time-Based Retrieval
```
Dataset Config:
  ArchivePathTemplate: "reports/{{year}}/{{month}}/{{franchiseNumber}}"

Structure:
  /reports/2025/06/F001/SalesReport-F001-2025-06.html
  /reports/2025/07/F001/SalesReport-F001-2025-07.html
  /reports/2025/08/F001/SalesReport-F001-2025-08.html

Best for: Month-over-month analysis, trend tracking
```

### Use Case 3: Department Structure
```
Dataset Config:
  ArchivePathTemplate: "archives/{{department}}/{{reportName}}/{{year}}/{{quarter}}"

Structure:
  /archives/Sales/SalesReport/2025/Q1/
  /archives/Marketing/CampaignReport/2025/Q1/
  /archives/Operations/EfficiencyReport/2025/Q1/

Best for: Large organizations with departments
```

### Use Case 4: Environment Separation
```
Dataset Config:
  ArchivePathTemplate: "data/{{environment}}/{{reportName}}/{{year}}/{{month}}/{{franchiseNumber}}"

Structure:
  /data/production/SalesReport/2025/06/F001/
  /data/staging/SalesReport/2025/06/F001/
  /data/development/SalesReport/2025/06/F001/

Best for: Multi-environment deployments
```

### Use Case 5: Flat Structure (Simple)
```
Dataset Config:
  ArchivePathTemplate: "{{franchiseNumber}}-{{year}}-{{month}}"

Structure:
  /F001-2025-06/SalesReport-F001-2025-06.html
  /F002-2025-06/SalesReport-F002-2025-06.html

Best for: Simple, flat organization
```

---

## Filename Format

**Always**: `{reportName}-{franchiseNumber}-{year}-{month}.html`

The filename is **independent** of the path template and always follows the standard format for consistency.

### Example Combinations
```
Path Template:    reports/{{year}}/{{quarter}}/{{franchiseNumber}}/{{reportName}}
Full Path Result: reports/2025/Q2/F001/SalesReport/

File in Path:     SalesReport-F001-2025-06.html

Complete URL:     .../reports/2025/Q2/F001/SalesReport/SalesReport-F001-2025-06.html
```

---

## Variable Substitution Rules

1. **Case Sensitive**: `{{Year}}` ? `{{year}}`
2. **Supports Spaces**: `{{ variable }}` works the same as `{{variable}}`
3. **Partial Matches**: Won't replace partial variable names
4. **Multiple Occurrences**: All occurrences replaced
5. **Missing Variables**: Replaced with empty string (creates path without that part)

### Examples
```
Template: reports/{{year}}/{{year}}/{{franchiseNumber}}
Context: {year: "2025", franchiseNumber: "F001"}
Result:  reports/2025/2025/F001/  ? (year appears twice, both replaced)

Template: data/{{Department}}/{{department}}
Context: {department: "Sales"}
Result:  data//Sales/  ? ({{Department}} not found, {{department}} replaced)

Template: archive/{{yearMonth}}
Context: {year: "2025", month: "06"}
Result:  archive/  ? (partial match doesn't work, yearMonth not in context)
```

---

## Logging Output

When reports are generated with dynamic paths:

```
INFO: Uploading HTML to blob storage with dynamic archive path...
INFO: Archive path template: reports/{{year}}/{{quarter}}/{{franchiseNumber}}/{{reportName}}
INFO: Substituted path: reports/2025/Q2/F001/SalesReport
INFO: Filename: SalesReport-F001-2025-06.html
INFO: Archive path template: reports/{{year}}/{{quarter}}/{{franchiseNumber}}/{{reportName}}
INFO: Substituted path: reports/2025/Q2/F001/SalesReport
INFO: Filename: SalesReport-F001-2025-06.html
INFO: HTML blob uploaded successfully to archive: reports/2025/Q2/F001/SalesReport/SalesReport-F001-2025-06.html
INFO: Archive structure: /reports/2025/Q2/F001/SalesReport/SalesReport-F001-2025-06.html
```

---

## Best Practices

### 1. Keep Templates Simple
```
? GOOD:     aireports/{{franchiseNumber}}/{{reportName}}/{{year}}/{{month}}
? COMPLEX:  archive/sub/{{franchiseNumber}}-{{reportName}}-{{year}}-{{month}}/data/reports/final
```

### 2. Use Consistent Variables
```
? GOOD:     If using {{franchise}}, use it everywhere, not sometimes {{franchise}} and sometimes {{franchiseNumber}}
```

### 3. Plan for Future Organization
```
? GOOD:     Design paths that accommodate growth
           - Use {{department}} even if only one department now
           - Use {{environment}} even if only production now
```

### 4. Document Custom Variables
```
? GOOD:     In dataset notes: "Uses context: franchiseNumber, reportName, quarter, department"
? BAD:      Leave it undocumented
```

### 5. Avoid Reserved Words
```
? GOOD:     {{franchiseNumber}}, {{reportName}}, {{division}}
? AVOID:    {{report}}, {{archive}} (might conflict with naming)
```

---

## Migration from Fixed Path

If you had the old fixed structure, migrate by setting:

```csharp
dataset.ArchivePathTemplate = "aireports/{{franchiseNumber}}/{{reportName}}/{{year}}/{{month}}";
await _datasetRepository.UpdateAsync(dataset);
```

This gives you the same structure but with full flexibility to change later.

---

## Query Examples

### Find Reports in Azure Portal
```
Template: archives/{{department}}/{{reportName}}/{{year}}/{{quarter}}

To find all Q2 2025 reports:
Navigate to: archives/*/*/2025/Q2/

To find all Sales reports:
Navigate to: archives/Sales/*/*/*/

To find specific franchise Sales reports:
Navigate to: archives/Sales/*/2025/*/SalesReport-F001-2025-*.html
```

---

## Build Status

? **Build Successful** - Ready to use

---

## Summary

| Feature | Before | After |
|---------|--------|-------|
| **Fixed Path** | ? `aireports/{franchise}/{report}/{year}/{month}` | ? Configurable |
| **Custom Variables** | ? None | ? Unlimited custom variables |
| **Path Control** | ? Code-only changes | ? Dataset configuration UI |
| **Dynamic** | ? Same for all datasets | ? Different per dataset |
| **Backward Compatible** | N/A | ? Yes (defaults to standard) |

---

**Your archive paths are now fully configurable!** ??
