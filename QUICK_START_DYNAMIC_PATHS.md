# ?? Quick Start: Dynamic Archive Paths

## 5-Minute Setup

### 1. What Changed
? New `ArchivePathTemplate` field on Dataset entity
? Reports now support configurable folder structures
? Use context variables to organize any way you want

### 2. Basic Usage

#### Keep Default (No Changes Needed)
```
Leave ArchivePathTemplate empty/null
?
Uses: aireports/{{franchiseNumber}}/{{reportName}}/{{year}}/{{month}}/
```

#### Use Custom Path
```csharp
var dataset = new Dataset
{
    Name = "Sales Report",
    ArchivePathTemplate = "reports/{{year}}/{{month}}/{{franchiseNumber}}"
};
```

### 3. Template Format
```
{{variableName}} ? Gets replaced with context value at runtime
```

### 4. Available Variables
| Variable | Where It Comes From |
|----------|-------------------|
| `{{franchiseNumber}}` | API call context |
| `{{reportName}}` | API call context |
| `{{year}}` | Auto-generated (current UTC year) |
| `{{month}}` | Auto-generated (current UTC month) |
| `{{quarter}}`| API call context |
| Any custom var | API call context |

### 5. Examples

#### Example 1: Date-First Organization
```
Template: reports/{{year}}/{{month}}/{{franchiseNumber}}
Result:   reports/2025/06/F001/
```

#### Example 2: Department-Based
```
Template: archives/{{department}}/{{reportName}}/{{year}}/{{quarter}}
Result:   archives/Sales/SalesReport/2025/Q2/
```

#### Example 3: Mixed Variables
```
Template: data/{{environment}}/{{franchiseNumber}}/{{year}}-{{month}}/{{reportName}}
Result:   data/production/F001/2025-06/SalesReport/
```

### 6. File Always Follows Standard Pattern
```
{reportName}-{franchiseNumber}-{year}-{month}.html

Examples:
- SalesReport-F001-2025-06.html
- QuarterlyAnalysis-F002-2025-Q2.html
- Analysis-default-2025-06.html
```

### 7. Full Path Example
```
Template:    reports/{{year}}/{{month}}/{{franchiseNumber}}
Folder:      reports/2025/06/F001/
File:        SalesReport-F001-2025-06.html
Complete:    reports/2025/06/F001/SalesReport-F001-2025-06.html
```

### 8. API Call With Context
```javascript
const context = {
    franchiseNumber: "F001",
    reportName: "SalesReport",
    quarter: "Q2",
    department: "Sales"
};

formData.append('contextArrayJson', JSON.stringify(context));
```

### 9. Database Migration (When Ready)
```bash
dotnet ef migrations add AddArchivePathTemplateToDataset
dotnet ef database update
```

### 10. Test It
1. Create/edit dataset with custom `ArchivePathTemplate`
2. Generate report through Swagger/API
3. Check Azure Portal ? aireports container
4. Verify folder structure matches template

---

## Most Common Templates

### For Multiple Franchises (RECOMMENDED)
```
aireports/{{franchiseNumber}}/{{reportName}}/{{year}}/{{month}}
```

### For Quarterly Reports
```
reports/{{year}}/{{quarter}}/{{franchiseNumber}}/{{reportName}}
```

### For Department Organization
```
archives/{{department}}/{{reportName}}/{{year}}/{{month}}/{{franchiseNumber}}
```

### For Time-Based Queries
```
reports/{{year}}/{{month}}/{{franchiseNumber}}
```

### For Simple Structure
```
reports/{{franchiseNumber}}/{{reportName}}
```

---

## Common Questions

**Q: Can I change the template after reports are generated?**
A: Yes! The new path template only applies to future reports. Old reports stay in their original locations.

**Q: What if I don't set ArchivePathTemplate?**
A: Uses default: `aireports/{{franchiseNumber}}/{{reportName}}/{{year}}/{{month}}`

**Q: Can I use custom variables?**
A: Yes! Pass any variables in the API context, and use them in your template.

**Q: What about filename?**
A: Always: `{reportName}-{franchiseNumber}-{year}-{month}.html` (you can't customize this, by design)

**Q: Is this backward compatible?**
A: 100% yes. Existing reports/datasets work unchanged.

**Q: How long can the template be?**
A: Max 500 characters (should be plenty).

---

## Files Modified

```
? src\vectorapp.Core\Config\Dataset.cs
   Added: ArchivePathTemplate property

? src\vectorapp.Application.Shared\Configuration\Dtos\DatasetDto.cs
   Added: ArchivePathTemplate property

? src\vectorapp.Application\Configuration\Agents\ReportAgentExecutor.cs
   Updated: Path building logic + new SubstituteContextVariables() method
```

---

## Build Status
? **Build successful** - Ready to deploy

---

## Next Steps

1. **Review** the full guide: `DYNAMIC_ARCHIVE_PATH_CONFIGURATION.md`
2. **Prepare** database migration when ready
3. **Test** with a sample dataset
4. **Deploy** with confidence

---

**You're all set! Archive paths are now dynamic and configurable.** ??
