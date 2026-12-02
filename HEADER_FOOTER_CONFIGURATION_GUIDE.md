# Header/Footer Configuration Guide for Reports

## Problem
The header was being rendered as visible HTML elements in the body instead of being positioned at the top of each page.

## Solution
Headers and footers must be configured as **plain text** in the Dataset, NOT as HTML. The system will automatically convert them to CSS `@page` rules.

## Configuration

### ReportHeader Field - What to Enter

Instead of entering HTML like:
```html
<header>
  <img src="..." height="30" />
  <span>{{Region}}\{{Store}}</span>
</header>
```

**Enter plain text:**
```
{{Region}} \ {{Store}}
```

or for multiple lines/information:
```
Mid-Atlantic \ Window World of the Carolinas
Generated: {{GeneratedDate}}
```

### ReportFooter Field - What to Enter

**Enter plain text:**
```
Page 1 of {{TotalPages}} | Report Generated: {{GeneratedDate}}
```

## How It Works

1. **You enter:** Plain text in the ReportHeader field
   ```
   Mid-Atlantic \ Window World of the Carolinas
   ```

2. **The system converts it to CSS @page rules:**
   ```css
   @page {
     @top-center {
       content: "Mid-Atlantic \ Window World of the Carolinas";
       font-size: 12px;
       color: #333;
       border-bottom: 2px solid #333;
       padding-bottom: 10px;
     }
   }
   ```

3. **Claude generates the HTML with these CSS rules**
4. **The header appears at the top of every page** in the PDF

## Key Points

| Aspect | Details |
|--------|---------|
| **Format** | Plain text only, NO HTML |
| **Images** | Not supported in headers/footers via CSS @page rules |
| **Variables** | Template variables like {{Region}}, {{Store}}, {{GeneratedDate}} work |
| **Styling** | Automatic: font-size 12px, color #333, border |
| **Placement** | Automatically repeats at top/bottom of every page |
| **Alignment** | Centered by default (@top-center, @bottom-center) |

## Examples

### Example 1: Simple Company Name
```
Dataset.ReportHeader = "Mid-Atlantic \ Window World of the Carolinas"
```

**Result:** Company name appears centered at the top of every page

### Example 2: Header with Variables
```
Dataset.ReportHeader = "{{Region}} \ {{Store}} - Report for {{ReportPeriod}}"
```

**Result:** With context array { Region: "Mid-Atlantic", Store: "Location 5", ReportPeriod: "Jan-May 2026" }
- Header becomes: "Mid-Atlantic \ Location 5 - Report for Jan-May 2026"
- Appears centered at top of every page

### Example 3: Footer with Generated Date
```
Dataset.ReportFooter = "Page {{PageNumber}} | Generated {{GeneratedDate}}"
```

**Result:** Footer appears centered at bottom of every page

## Styling Customization

The headers/footers automatically get:
- Font size: 12px (header) / 10px (footer)
- Color: #333 (header) / #666 (footer)
- Border: 2px solid #333 (header bottom) / 1px solid #ccc (footer top)
- Padding: 10px

If you need different styling, you can:
1. Modify the `GenerateHtmlReportAsync` method in `ReportAgentExecutor.cs`
2. Change the values in the `@top-center` or `@bottom-center` CSS blocks

## What NOT to Do

? **Don't enter HTML:**
```
<header><img src="..." /><span>Company Name</span></header>
```

? **Don't use fixed/absolute positioning:**
```
<div style="position: fixed; top: 0;">Header</div>
```

? **Don't use multiple lines in plain text:**
```
Line 1
Line 2
Line 3
```
(Use single-line plain text with separators like "|" or "\")

## Testing

1. Set `Dataset.ReportHeader = "My Company Name"`
2. Set `Dataset.ReportFooter = "Page 1"`
3. Generate a report
4. Check the PDF:
   - ? Company name appears at top of each page
   - ? Page footer appears at bottom of each page
   - ? Main report content is properly formatted below header
   - ? Headers/footers don't overlap with content

## Files Modified
- `src\vectorapp.Application\Configuration\Agents\ReportAgentExecutor.cs`
  - Enhanced header/footer instructions to Claude
  - Added explicit "DO NOT CREATE HEADER/FOOTER HTML ELEMENTS" instruction
  - Improved CSS @page rule documentation
