# Header/Footer Update - Full HTML Support

## What Changed

Previously, headers/footers were limited to plain text via CSS `@page` rules. Now they support **full HTML including images, styling, and complex layouts**.

## How to Use

### In Your Dataset Configuration:

**ReportHeader:** Enter HTML code
```html
<div style="padding: 10px; border-bottom: 2px solid #333;">
  <img src="https://ww360-v3.azurewebsites.net//assets/common/images/app-logo-on-light-insert.png" height="30" />
  <span style="margin-left: 10px;">{{Region}} \ {{Store}}</span>
</div>
```

**ReportFooter:** Enter HTML code
```html
<div style="padding: 10px; border-top: 1px solid #ccc; text-align: center;">
  Page {{PageNumber}}
</div>
```

That's it! No complex configuration needed.

## Generated PDF Output

The system will:
1. Take your HTML
2. Wrap it in a `<header>` element with `position: fixed; top: 0;`
3. Add a `<footer>` element with `position: fixed; bottom: 0;`
4. Automatically pad the body content to prevent overlap
5. Repeat the header/footer on every page

**Result:**
```
???????????????????????????????????????
?  [Header with Logo and Text]        ?  ? Fixed at top
???????????????????????????????????????
?                                     ?
?  Main Report Content                ?  ? Padded to avoid overlap
?  (Tables, Charts, Data)             ?
?                                     ?
???????????????????????????????????????
?  Page 1                             ?  ? Fixed at bottom
???????????????????????????????????????
```

## Key Features

? **Images:** Full support for `<img>` tags  
? **Styling:** Inline CSS with colors, borders, padding  
? **Variables:** {{Region}}, {{Store}}, {{GeneratedDate}}, etc.  
? **Layout:** Divs, spans, and HTML structure  
? **Multi-page:** Repeats on every page automatically  
? **PDF Ready:** Renders correctly in Puppeteer to PDF  

## Code Changes

### File: `ReportAgentExecutor.cs`

**What changed:**
1. Updated header/footer prompt to Claude:
   - Now tells Claude to create `<header>` and `<footer>` elements
   - Instructs use of `position: fixed` for positioning
   - Passes your HTML directly instead of trying to escape it

2. Updated main prompt:
   - Added `<header>` and `<footer>` to body structure
   - Explained padding for content to avoid overlap
   - Clarified that headers/footers can contain HTML

3. Removed CSS escaping:
   - Old code tried to escape HTML for CSS `@page` rules
   - New code passes HTML directly to Claude

## Examples

### Example 1: Professional Header with Logo
```html
<div style="display: flex; align-items: center; padding: 15px; background-color: #f0f0f0; border-bottom: 2px solid #003366;">
  <img src="https://example.com/logo.png" height="40" style="margin-right: 15px;" />
  <div>
    <div style="font-weight: bold; font-size: 14px;">{{Region}}</div>
    <div style="font-size: 12px; color: #666;">{{Store}}</div>
  </div>
</div>
```

### Example 2: Simple Text Header
```html
<div style="padding: 10px; text-align: center; border-bottom: 1px solid #999; font-weight: bold;">
  {{Region}} \ {{Store}} - Report for {{ReportPeriod}}
</div>
```

### Example 3: Footer with Details
```html
<div style="padding: 10px; border-top: 1px solid #ccc; display: flex; justify-content: space-between; font-size: 10px;">
  <span>Generated: {{GeneratedDate}}</span>
  <span>Report ID: {{ReportId}}</span>
</div>
```

## Testing Checklist

- [ ] Create a dataset with HTML header/footer
- [ ] Include an image URL in the header
- [ ] Use template variables like {{Region}}
- [ ] Generate a report
- [ ] Open the PDF and verify:
  - [ ] Header appears at the top of all pages
  - [ ] Footer appears at the bottom of all pages
  - [ ] Main content is not overlapped
  - [ ] Image loads correctly
  - [ ] Template variables are replaced
  - [ ] Styling looks correct

## Next Steps

1. Update your Dataset `ReportHeader` field with HTML
2. Update your Dataset `ReportFooter` field with HTML
3. Generate a new report
4. Check the PDF output
5. Adjust HTML/styling as needed

No code changes needed - just update the Dataset fields!
