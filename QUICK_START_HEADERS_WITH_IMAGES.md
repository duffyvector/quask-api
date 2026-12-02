# Quick Start - Headers/Footers with Images

## The Simple Answer

Yes, you can now use full HTML with images in headers and footers!

## Quick Example

**Copy this into your Dataset.ReportHeader:**

```html
<div style="padding: 10px; border-bottom: 2px solid #333;">
  <img src="https://ww360-v3.azurewebsites.net/assets/common/images/app-logo-on-light-insert.png" height="30" />
  <span style="margin-left: 10px; font-weight: bold;">{{Region}} \ {{Store}}</span>
</div>
```

**Copy this into your Dataset.ReportFooter:**

```html
<div style="padding: 10px; border-top: 1px solid #ccc; text-align: center; font-size: 10px;">
  Page {{PageNumber}}
</div>
```

**Generate a report** ? Done!

## That's It!

- ? Images work
- ? Styling works
- ? Variables like {{Region}} work
- ? Header/footer repeats on every page
- ? Content won't overlap

## More Examples

### Minimal Header
```html
<div style="border-bottom: 1px solid #999; padding: 5px;">Company Name</div>
```

### Fancy Header
```html
<table style="width: 100%; border-bottom: 2px solid #333;">
  <tr>
    <td style="padding: 10px;">
      <img src="https://example.com/logo.png" height="35" />
    </td>
    <td style="text-align: right; padding: 10px;">
      <div style="font-weight: bold;">{{Region}}</div>
      <div style="font-size: 12px;">{{Store}}</div>
    </td>
  </tr>
</table>
```

### Simple Footer
```html
<div style="border-top: 1px solid #999; padding: 5px; text-align: center; font-size: 9px;">
  Page {{PageNumber}} | {{GeneratedDate}}
</div>
```

## Available Variables

Use these in your HTML - they'll be replaced automatically:
- `{{Region}}` 
- `{{Store}}`
- `{{ReportPeriod}}`
- `{{GeneratedDate}}`
- Any other variables from your context

## Tips

1. **Use inline styles** - Add `style="..."` directly in the HTML tags
2. **Keep it simple** - Basic HTML and CSS work best
3. **Test with your data** - Generate one report and check the PDF
4. **Images need full URLs** - `https://example.com/image.png` (not relative paths)
5. **No JavaScript** - Won't work in PDFs

## If Something Doesn't Work

- Check the PDF output for:
  - Is the header/footer there?
  - Is the image loading?
  - Is the content overlapping?
  - Are variables replaced correctly?
- Simplify the HTML and try again
- Test with just text first, then add styling
