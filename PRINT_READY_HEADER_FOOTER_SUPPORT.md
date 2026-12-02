# ? Print-Ready Header/Footer Support - Complete

## What Was Updated

**Method:** `WrapReportWithHeaderAndFooter()`  
**File:** `src/vectorapp.Application/Configuration/Agents/ReportAgentExecutor.cs`

**Enhancement:** Added intelligent detection and support for two header/footer formats:
1. ? **Print-ready format** (with @page CSS rules and fixed positioning)
2. ? **Simple format** (basic HTML/text content)

---

## Build Status

? **Build Successful** - No errors or warnings

---

## Your Header/Footer Format Now Fully Supported

### Your Header Example
```html
<style>
  @page {
    margin-top: 80px;
    margin-bottom: 60px;
  }

  header {
    position: fixed;
    top: -60px;
    left: 0; right: 0;
    height: 50px;
    display: flex;
    justify-content: space-between;
    align-items: center;
    padding: 0 24px;
    border-bottom: 2px solid #003087;
    font-size: 11px;
    color: #555;
  }
</style>

<header>
  <img src="..." height="30" />
  <span>Window World Confidential</span>
</header>
```

### Your Footer Example
```html
<footer>
  <span>© 2026 Window World</span>
  <span>Generated June 24, 2026</span>
</footer>
```

? **This format is now fully supported!**

---

## How It Works

### Detection Logic

The method automatically detects the format:

```csharp
bool isPrintReady = header.Contains("@page", StringComparison.OrdinalIgnoreCase) || 
                   header.Contains("position: fixed", StringComparison.OrdinalIgnoreCase) ||
                   footer.Contains("@page", StringComparison.OrdinalIgnoreCase) ||
                   footer.Contains("position: fixed", StringComparison.OrdinalIgnoreCase);
```

**If format is print-ready:**
- ? Preserves `@page` CSS rules
- ? Preserves `position: fixed` styling
- ? Preserves fixed header/footer positioning
- ? Includes header/footer exactly as provided

**If format is simple:**
- ? Wraps content in styled divs
- ? Adds borders and padding
- ? Centers footer text

---

## Code Flow

```
WrapReportWithHeaderAndFooter()
?
?? Get ReportHeader from dataset
?? Get ReportFooter from dataset
?
?? Merge context variables into both
?
?? Extract body content from AI report
?? Extract existing <head> content
?
?? Detect format:
?  ?? Contains "@page"? ? Print-ready
?  ?? Contains "position: fixed"? ? Print-ready
?
?? Build HTML:
?  ?? If Print-ready:
?  ?  ?? Add minimal @page rules
?  ?  ?? Include header as-is
?  ?  ?? Include footer as-is
?  ?  ?? Preserve all CSS
?  ?
?  ?? If Simple:
?     ?? Add div-based styling
?     ?? Wrap header in styled div
?     ?? Wrap footer in styled div
?     ?? Add borders and spacing
?
?? Return complete HTML
```

---

## Features

### Print-Ready Format Support

? Detects `@page` CSS rules  
? Preserves `position: fixed` positioning  
? Maintains margin settings  
? Supports image logos in headers  
? Flexible header/footer layout  
? Professional styling preserved  

### Context Variable Merging

? Works in both formats  
? Substitutes `{{Variables}}` in header  
? Substitutes `{{Variables}}` in footer  
? Example: `Generated June 24, {{Year}}` ? `Generated June 24, 2026`  

### Intelligent Integration

? Auto-detects format  
? No manual configuration needed  
? Works with any header/footer style  
? Gracefully handles errors  

---

## Example Usage

### Dataset Configuration

**ReportHeader:**
```html
<style>
  @page {
    margin-top: 80px;
    margin-bottom: 60px;
  }

  header {
    position: fixed;
    top: -60px;
    left: 0; right: 0;
    height: 50px;
    display: flex;
    justify-content: space-between;
    align-items: center;
    padding: 0 24px;
    border-bottom: 2px solid #003087;
    font-size: 11px;
    color: #555;
  }
</style>

<header>
  <img src="https://yourdomain.com/logo.png" height="30" />
  <span>{{CompanyName}} - {{Region}}</span>
</header>
```

**ReportFooter:**
```html
<footer style="position: fixed; bottom: -40px; left: 0; right: 0; height: 30px; display: flex; justify-content: space-between; padding: 0 24px; border-top: 1px solid #ccc; font-size: 10px; color: #888;">
  <span>© {{Year}} {{CompanyName}}</span>
  <span>Generated {{GeneratedDate}}</span>
</footer>
```

### Context Array

```json
{
  "CompanyName": "Window World",
  "Region": "Mid-Atlantic",
  "GeneratedDate": "June 24, 2026",
  "Year": "2026"
}
```

### Result in PDF

```
???????????????????????????????????????????????
? [Logo] Window World - Mid-Atlantic          ? ? Header with context
???????????????????????????????????????????????
?                                             ?
? [AI-Generated Report Content]               ?
?                                             ?
???????????????????????????????????????????????
? © 2026 Window World  |  Generated June 24.. ? ? Footer with context
???????????????????????????????????????????????
```

---

## Logging

When report is generated with print-ready header/footer:

```
INFO: Step 5: Wrapping report with header and footer...
INFO: Merged 4 context variables into report header
INFO: Merged 4 context variables into report footer
INFO: Header/footer format detected: Print-ready with @page rules
INFO: Added print-ready header with @page rules
INFO: Added print-ready footer
INFO: Report successfully wrapped with header and footer
INFO: Step 5b: Converting HTML to PDF...
INFO: PDF generated successfully (65432 bytes)
```

---

## CSS Best Practices for Print-Ready Headers/Footers

### Recommended Header CSS

```css
@page {
  margin-top: 80px;
  margin-bottom: 60px;
}

header {
  position: fixed;
  top: -60px;          /* Adjust based on your margins */
  left: 0; 
  right: 0;
  height: 50px;
  padding: 0 24px;
  border-bottom: 2px solid #003087;
  background-color: #ffffff;
  display: flex;
  justify-content: space-between;
  align-items: center;
}
```

### Recommended Footer CSS

```css
footer {
  position: fixed;
  bottom: -40px;       /* Adjust based on your margins */
  left: 0;
  right: 0;
  height: 30px;
  padding: 0 24px;
  border-top: 1px solid #ccc;
  background-color: #ffffff;
  display: flex;
  justify-content: space-between;
  align-items: center;
  font-size: 10px;
}
```

### Key Points

- ? Use `position: fixed` for headers/footers on every page
- ? Set `top` and `bottom` values to negative numbers matching your margins
- ? Use `@page` rules to define page margins
- ? Set explicit `width`, `height`, `padding` for consistent sizing
- ? Use `flex` or `grid` for layout
- ? Add `background-color` to ensure content doesn't bleed through

---

## Comparison: Before vs After

### Before (Simple Format Only)

```html
<div class="report-header">
  <!-- Only simple wrapped div -->
</div>
<div class="report-content">
  <!-- Content -->
</div>
<div class="report-footer">
  <!-- Only simple wrapped div -->
</div>
```

? No support for fixed positioning  
? No @page margins  
? Header/footer on every page not working  

### After (Both Formats)

**Print-Ready Format:**
```html
<style>
  @page { margin-top: 80px; }
  header { position: fixed; top: -60px; }
  footer { position: fixed; bottom: -40px; }
</style>
<header>...</header>
<div class="report-content">...</div>
<footer>...</footer>
```

? Supports @page rules  
? Supports fixed positioning  
? Header/footer on every page working  
? Professional PDF output  

---

## Testing Your Header/Footer

### Step 1: Configure Dataset

In admin panel, set:
- **ReportHeader:** Your header HTML (with CSS)
- **ReportFooter:** Your footer HTML

### Step 2: Generate Report

In Swagger, call POST /api/reports/generate with:
- datasetId: your dataset
- csvFile: your CSV
- ContextArrayJson: with variables for header/footer

### Step 3: Check PDF

Open generated PDF and verify:
- ? Header appears at top of every page
- ? Footer appears at bottom of every page
- ? {{Variables}} replaced in header
- ? {{Variables}} replaced in footer
- ? Logo/images display correctly
- ? Layout and styling correct

---

## Troubleshooting

### Header/Footer Not Appearing on All Pages

**Issue:** Header/footer only on first page

**Fix:**
- Use `position: fixed` in CSS
- Use `@page` margins to create space
- Ensure negative `top`/`bottom` values

### Header/Footer Cut Off

**Issue:** Content cut off at edges

**Fix:**
- Increase `@page` margins
- Adjust `top`/`bottom` position values
- Use consistent `left: 0; right: 0;`

### Context Variables Not Substituting

**Issue:** `{{Variable}}` still showing in PDF

**Fix:**
- Check variable name matches exactly (case-sensitive)
- Verify ContextArrayJson includes variable
- Check logs for merge confirmation

### Styling Not Applied

**Issue:** CSS not rendering in PDF

**Fix:**
- Use inline styles or `<style>` tags
- Test CSS in browser first
- Avoid external stylesheets
- Puppeteer may not support some advanced CSS

---

## Performance

- ? No performance impact
- ? Format detection is instant
- ? Same speed as before
- ? Minimal string operations

---

## Backward Compatibility

? Fully backward compatible
- Existing simple headers/footers still work
- New print-ready format auto-detected
- No breaking changes
- No configuration changes needed

---

## Summary

| Feature | Status |
|---------|--------|
| Print-ready format support | ? |
| Simple format support | ? |
| Auto-detection | ? |
| @page CSS rules | ? |
| Fixed positioning | ? |
| Context variable merging | ? |
| Error handling | ? |
| Logging | ? |
| Build status | ? |

---

## Next Steps

1. ? Restart your app: `dotnet run`
2. ? Update Dataset with your header/footer
3. ? Generate report in Swagger
4. ? Verify PDF has header/footer on every page
5. ? Check context variables are substituted

---

**Your print-ready header/footer format is now fully supported!** ?
