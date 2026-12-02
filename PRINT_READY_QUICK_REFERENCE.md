# ? Print-Ready Header/Footer - Quick Reference

## Your Format Now Works! ?

Your print-ready header/footer format with:
- `@page` CSS rules ?
- `position: fixed` ?
- Logos and images ?
- Professional styling ?

All fully supported now!

---

## How to Use

### ReportHeader in Dataset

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

### ReportFooter in Dataset

```html
<footer>
  <span>© {{Year}} {{CompanyName}}</span>
  <span>Generated {{GeneratedDate}}</span>
</footer>
```

### Send in Swagger

```json
{
  "CompanyName": "Window World",
  "Region": "Mid-Atlantic",
  "Year": "2026",
  "GeneratedDate": "June 24, 2026"
}
```

### Result in PDF

```
???????????????????????????????????????????
[Logo] Window World - Mid-Atlantic    ? Header (every page)
???????????????????????????????????????????

[Report Content]

???????????????????????????????????????????
© 2026 Window World | Generated June 24.. ? Footer (every page)
???????????????????????????????????????????
```

---

## What's Detected Automatically

```
Detects Print-Ready if:
?? Contains "@page"
?? Contains "position: fixed"
?? Contains "<header>" or "<footer>" with CSS

Detects Simple if:
?? Just text/HTML without above
```

---

## Key CSS Properties

For headers/footers to appear on every page:

```css
@page {
  margin-top: 80px;      /* Top margin for header */
  margin-bottom: 60px;   /* Bottom margin for footer */
}

header {
  position: fixed;       /* Critical: appears on all pages */
  top: -60px;           /* Position relative to margin */
  left: 0; right: 0;    /* Full width */
  height: 50px;         /* Height of header */
  background-color: #fff; /* Prevents bleed-through */
}

footer {
  position: fixed;       /* Critical: appears on all pages */
  bottom: -40px;        /* Position relative to margin */
  left: 0; right: 0;    /* Full width */
  height: 30px;         /* Height of footer */
}
```

---

## Format Detection

Automatic detection - no configuration needed!

```
Your Header HTML
       ?
Contains "@page" or "position: fixed"?
       ?? YES ? Print-ready format
       ?        (preserves @page, fixed positioning)
       ?
       ?? NO ? Simple format
                (wraps in styled divs)
```

---

## Context Variables

Use in header/footer:

```
{{CompanyName}}
{{Region}}
{{Year}}
{{GeneratedDate}}
{{Manager}}
{{Any Variable You Send}}
```

Example:
```html
<!-- In Dataset: -->
<header>
  <span>{{CompanyName}} Report - {{Region}}</span>
</header>

<!-- In ContextArrayJson: -->
{"CompanyName":"Window World","Region":"Mid-Atlantic"}

<!-- Result in PDF: -->
Window World Report - Mid-Atlantic
```

---

## Testing

1. Update Dataset with your header/footer
2. Generate report in Swagger
3. Check PDF:
   - ? Header on every page?
   - ? Footer on every page?
   - ? {{Variables}} replaced?
   - ? Logo/images display?
   - ? Styling looks correct?

---

## Common Issues & Fixes

| Issue | Fix |
|-------|-----|
| Header only on first page | Add `position: fixed` |
| Header cut off | Increase `@page` margin and adjust `top` |
| Variables not replacing | Check case matches: {{Year}} not {{year}} |
| Styling not applying | Use inline `<style>` tags |
| Logo not showing | Use absolute URL, not relative path |

---

## Before vs After

**Before:**
```
Simple div-based layout only
No support for @page rules
No fixed positioning
Header/footer not on every page
```

**After:**
```
? Print-ready format with @page
? Fixed positioning supported
? Header/footer on every page
? Professional PDF output
? Auto-detected, no config needed
```

---

**Your print-ready headers and footers now work perfectly!** ?
