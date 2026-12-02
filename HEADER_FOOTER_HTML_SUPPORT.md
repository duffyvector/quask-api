# Header/Footer Configuration with HTML Support

## Overview
Headers and footers can now be HTML elements with images, styling, and complex layouts using fixed positioning.

## Configuration

### ReportHeader Field - Supports HTML

You can now enter full HTML for your header:

```html
<div style="padding: 10px; border-bottom: 2px solid #333;">
  <img src="https://ww360-v3.azurewebsites.net//assets/common/images/app-logo-on-light-insert.png" height="30" />
  <span style="margin-left: 10px; font-weight: bold;">{{Region}} \ {{Store}}</span>
</div>
```

### ReportFooter Field - Supports HTML

Similarly for footers:

```html
<div style="padding: 10px; border-top: 1px solid #ccc; text-align: center; font-size: 10px;">
  Page {{PageNumber}} | Generated: {{GeneratedDate}}
</div>
```

## How It Works Now

1. **You enter:** HTML code in the ReportHeader/ReportFooter fields
2. **Claude receives:** The HTML code as-is
3. **Claude generates:** 
   - A `<header>` element at the top of the body with fixed positioning
   - A `<footer>` element at the bottom of the body with fixed positioning
   - CSS styling to position them and pad the content appropriately
4. **Result:** Header/footer appears on every page with images, styling, etc.

## Key Points

| Aspect | Details |
|--------|---------|
| **Format** | Full HTML - images, divs, spans, styling all supported |
| **Images** | Yes! `<img src="...">` works perfectly |
| **Variables** | Template variables like {{Region}}, {{Store}} work in the HTML |
| **Positioning** | Fixed positioning - repeats on every page |
| **Content Padding** | Body gets automatic top/bottom padding to avoid overlap |
| **Styling** | Inline styles or CSS in the `<style>` tag |

## Examples

### Example 1: Header with Logo and Company Name
```html
<div style="padding: 15px; border-bottom: 2px solid #003366; background-color: #f5f5f5;">
  <img src="https://ww360-v3.azurewebsites.net//assets/common/images/app-logo-on-light-insert.png" height="35" />
  <span style="margin-left: 15px; font-size: 14px; font-weight: bold;">{{Region}} \ {{Store}}</span>
</div>
```

**Result:** Logo and company name appear centered at the top of every page

### Example 2: Header with Multiple Lines
```html
<div style="padding: 10px 20px; border-bottom: 2px solid #333;">
  <div style="font-weight: bold; font-size: 14px;">{{Region}} - {{Store}}</div>
  <div style="font-size: 11px; color: #666;">Report for {{ReportPeriod}}</div>
  <div style="font-size: 10px; color: #999;">Generated: {{GeneratedDate}}</div>
</div>
```

**Result:** Multi-line header with formatted information on every page

### Example 3: Footer with Page Count
```html
<div style="padding: 10px; border-top: 1px solid #ccc; text-align: right; font-size: 10px;">
  <span style="margin-right: 20px;">Page {{PageNumber}}</span>
  <span>Report ID: {{ReportId}}</span>
</div>
```

**Result:** Footer appears at the bottom of every page

## Generated HTML Structure

Claude will generate something like this:

```html
<!DOCTYPE html>
<html>
<head>
  <title>Report Title</title>
  <style>
    body {
      font-family: Arial, sans-serif;
      padding-top: 100px;
      padding-bottom: 80px;
      margin: 0;
    }
    header {
      position: fixed;
      top: 0;
      left: 0;
      right: 0;
      width: 100%;
      background-color: #f5f5f5;
      border-bottom: 2px solid #333;
      padding: 10px 20px;
      box-sizing: border-box;
    }
    footer {
      position: fixed;
      bottom: 0;
      left: 0;
      right: 0;
      width: 100%;
      border-top: 1px solid #ccc;
      padding: 10px 20px;
      box-sizing: border-box;
      font-size: 10px;
    }
  </style>
</head>
<body>
  <header>
    <!-- Your header HTML here -->
  </header>
  
  <footer>
    <!-- Your footer HTML here -->
  </footer>
  
  <!-- Main report content here -->
  
</body>
</html>
```

## CSS Details

The system automatically handles:
- `position: fixed` - keeps header/footer visible on every page
- `width: 100%` - spans full page width
- `box-sizing: border-box` - padding doesn't add to width
- `padding` on body - prevents content overlap with header/footer
- `z-index` management (if needed)

## Template Variables Supported

Use these in your header/footer HTML:
- `{{Region}}` - From context data
- `{{Store}}` - From context data
- `{{ReportPeriod}}` - From context data
- `{{GeneratedDate}}` - From context data
- `{{PageNumber}}` - Page count in PDF
- Any other variables from your context array

## Important Notes

?? **Things to Remember:**
1. The HTML is inserted as-is into the `<header>` and `<footer>` elements
2. Keep styling simple - complex JavaScript won't work
3. Images must have absolute URLs (not relative paths)
4. Test with your specific HTML to ensure it renders correctly in PDF
5. The body will have automatic padding - you don't need to add it yourself

? **What Works:**
- Images with `<img>` tags
- Inline styles: `style="..."`
- Text formatting: bold, italic, colors
- Divs and spans for layout
- Template variables
- Basic HTML elements

? **What Doesn't Work:**
- JavaScript
- External stylesheets (only inline CSS)
- Complex CSS Grid/Flexbox (use inline styles instead)
- Fixed height headers (let them size naturally)

## Testing

1. Set your HTML in `Dataset.ReportHeader`
2. Set any footer HTML in `Dataset.ReportFooter`
3. Generate a report
4. Check the PDF:
   - ? Header appears at top with images
   - ? Footer appears at bottom
   - ? Content doesn't overlap header/footer
   - ? Header/footer repeats on each page
   - ? Template variables are replaced correctly

## Files Modified
- `src\vectorapp.Application\Configuration\Agents\ReportAgentExecutor.cs`
  - Changed from CSS @page rules to fixed-positioned HTML elements
  - Updated header/footer prompt section
  - Improved main prompt to support HTML headers/footers
