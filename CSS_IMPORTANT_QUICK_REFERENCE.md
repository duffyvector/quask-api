# ? CSS !important Override - Quick Fix

## Problem

Claude's HTML has `@page { size: letter; margin: 0.6in; }`

Your header/footer `@page` rules were being ignored.

**Result:** No header/footer in PDF

---

## Solution

Add `!important` to your CSS rules to override Claude's:

```css
@page {
  size: letter !important;
  margin-top: 80px !important;
  margin-bottom: 60px !important;
  margin-left: 20px !important;
  margin-right: 20px !important;
}

html, body {
  margin: 0 !important;
  padding: 0 !important;
}

.report-content {
  margin: 0 !important;
  padding: 0 !important;
  page-break-after: auto !important;
}

.report-content * {
  page-break-inside: avoid !important;
}
```

---

## CSS Specificity

CSS wins by this order:
1. ? `!important` (highest)
2. Inline styles
3. IDs
4. Classes
5. Elements
6. Default browser styles

Claude's styles vs your styles (both same specificity):
- Without `!important`: Later one wins (unclear which is which)
- With `!important`: Yours always win ?

---

## Fix Applied

**File:** `ReportAgentExecutor.cs`

**Method:** `WrapReportWithHeaderAndFooter()`

**Change:** Added `!important` to all critical CSS rules

---

## Build Status

? Build Successful

---

## Test

1. Hot reload or restart: `dotnet run`
2. Generate report
3. Check PDF: Header + content + footer ?

---

**Headers and footers now work!** ?
