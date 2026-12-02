# Fix: Footer Content Appearing in Header Section

## Problem
The footer content was appearing in the header section of both the PDF and HTML versions. This was caused by Claude not properly separating and isolating the header and footer elements using CSS page selectors.

## Root Cause
The previous AI prompt was using generic `@page` rules that were not specific enough. Claude was either:
1. Not properly implementing the `@page` selectors to hide elements
2. Creating duplicate content in multiple places
3. Not using proper element IDs to target specific sections

## Solution
Updated the AI prompt to be much more explicit and specific:

### 1. **Added Unique Element IDs**
```html
<header id="page-header">  <!-- Only shows on first page -->
<footer id="page-footer">  <!-- Only shows on last page -->
<main id="report-content"> <!-- Main content area -->
```

### 2. **Explicit CSS Rules with IDs**
```css
@page :not(:first) {
  header#page-header {
    display: none !important;
  }
}

@page :not(:last) {
  footer#page-footer {
    display: none !important;
  }
}
```

### 3. **Clear HTML Structure Template**
Provided Claude with a complete HTML structure template showing exactly where each element should go:
```html
<header id="page-header">
  <!-- Header content here -->
</header>

<main id="report-content">
  <!-- All report content here -->
</main>

<footer id="page-footer">
  <!-- Footer content here -->
</footer>
```

### 4. **Enhanced Prompt Instructions**
- Made it clear that header should be placed FIRST in the body
- Made it clear that footer should be placed LAST in the body (after all main content)
- Added `page-break-after: always` to header to separate it
- Added `page-break-before: always` to footer to separate it
- Used `!important` flag to ensure CSS rules are applied

## Key Changes Made

### File: `src\vectorapp.Application\Configuration\Agents\ReportAgentExecutor.cs`

#### Change 1: Header/Footer Prompt Section
- Changed from generic `@page:first` and `@page:last` to more specific ID-based selectors
- Added explicit page attribute declarations
- Added `!important` flag to hide rules
- Made instructions more step-by-step

#### Change 2: Full Prompt Section
- Provided complete HTML structure template
- Added example CSS showing proper usage
- Added section-by-section comments in HTML structure
- Made it clear to use `<header id="page-header">` and `<footer id="page-footer">`
- Explained that `<main>` should contain all report content

## How It Works Now

1. **First Page**: Shows header, then main content
2. **Middle Pages**: Shows only main content (header and footer hidden)
3. **Last Page**: Shows main content, then footer

## Browser Support
This solution uses:
- CSS `@page` pseudo-selectors (supported in modern browsers and Puppeteer)
- ID-based element selectors
- `display: none` with `!important` flag for reliable hiding

## Testing Recommendations
1. Generate a multi-page report
2. Check page 1 - should have header only
3. Check page 2+ (if applicable) - should have no header or footer
4. Check last page - should have footer only
5. Verify HTML version displays correctly in browser
6. Verify PDF version renders correctly

## Alternative Approaches Considered
1. **Fixed positioning**: Would cause overlapping content
2. **Absolute positioning**: Would break normal document flow and pagination
3. **Display: none on body level**: Would need per-page styling (CSS can't do this easily)
4. **Separate body sections**: Would complicate structure

The chosen approach (ID-based `@page` rules) is the most reliable for both HTML browsers and PDF generators like Puppeteer.
