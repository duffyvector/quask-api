# Fixes Applied: Headers/Footers and Variable Replacement

## Problems Identified

From your PDF output, two issues were evident:

1. **Header/Footer not rendering**: The header/footer elements weren't appearing in the final PDF
2. **Variables not being replaced**: The `{{Region}}` and `{{Store}}` placeholders weren't being substituted with actual values

## Root Causes

### Issue 1: Headers/Footers Not Rendering
The original code was using vague instructions for Claude to use "CSS @page rules" but wasn't providing:
- Specific CSS syntax requirements
- The exact positioning strategy (absolute positioning with negative margins)
- Instructions to NOT use Puppeteer's `DisplayHeaderFooter` option
- Proper viewport height configuration

### Issue 2: Variables Not Being Replaced
The prompt to Claude was telling it to generate HTML but wasn't explicitly instructing it to:
- Replace template variables in the output (it was keeping `{{Region}}` literally)
- Understand that context variables must be substituted before PDF generation

## Fixes Applied

### Fix 1: Enhanced AI Prompt for Headers/Footers

**File**: `src/vectorapp.Application/Configuration/Agents/ReportAgentExecutor.cs`

**Method**: `GenerateHtmlReportAsync` - Updated header/footer prompt section

**Changes**:
- Provides Claude with **exact CSS syntax** for header/footer positioning
- Shows the precise absolute positioning values: `top: -1.1in` and `bottom: -1.1in`
- Explains the CSS @page rule structure with proper margins
- Explicitly states to NOT use `displayHeaderFooter` and instead use CSS
- Instructs Claude to wrap main content with proper top padding

**Example for Claude**:
```css
@page {
  size: A4 portrait;
  margin-top: 1.2in;
  margin-bottom: 1.2in;
}

<div style="position: absolute; top: -1.1in; left: 0; right: 0; height: 1in;">
  {header_content}
</div>
```

### Fix 2: Explicit Variable Replacement Instruction

**File**: `src/vectorapp.Application/Configuration/Agents/ReportAgentExecutor.cs`

**Method**: `GenerateHtmlReportAsync` - Updated main prompt

**Changes**:
- Added explicit instruction: "Replace ALL template variables like {{Region}}, {{Store}}, etc. with actual values from the DATA section"
- Added warning: "Do NOT output template variables in the final HTML - they must be replaced with real data"
- Clarified: "Do NOT include any markdown code blocks or explanations"

### Fix 3: Improved Variable Substitution Logic

**File**: `src/vectorapp.Application/Configuration/Agents/ReportAgentExecutor.cs`

**Methods**:
- `MergeContextIntoPrompt` - Enhanced logging for debugging
- `WrapReportWithHeaderAndFooter` - Enhanced logging and explicit variable matching

**Changes**:
- Added detailed logging to track which variables are being replaced
- Added explicit pattern checking before replacement
- Better error handling and fallback behavior
- More informative log messages for debugging

### Fix 4: PDF Viewport Height Adjustment

**File**: `src/vectorapp.Application/Configuration/Agents/ReportAgentExecutor.cs`

**Method**: `ConvertHtmlToPdfAsync`

**Changes**:
- Increased viewport height from 800px to 1600px for better page layout
- Added logging for HTML encoding and PDF generation steps
- Ensured `PrintBackground: true` is set (critical for rendering positioned elements)
- Confirmed `DisplayHeaderFooter: false` (using CSS instead)

## How It Works Now

### Variable Replacement Flow

1. **User Uploads CSV with Context**
   ```json
   {
     "Region": "Mid-Atlantic",
     "Store": "Window World",
     "ProjectName": "Q4 Sales Report"
   }
   ```

2. **Context is merged into system prompt**
   - Variables become part of the DATA section Claude sees
   - System prompt receives context variables for substitution

3. **AI generates HTML**
   - Claude sees the actual values in the DATA section
   - Claude receives explicit instruction to replace `{{Region}}` with actual value
   - Claude outputs HTML with "Mid-Atlantic" instead of `{{Region}}`

4. **Post-generation substitution**
   - Code performs final replacement pass on any remaining placeholders
   - Catches any variables Claude may have left unresolved

### Header/Footer Flow

1. **Dataset has ReportHeader and ReportFooter configured**
   - Example: "Report generated on {{Date}} by {{Department}}"

2. **Enhanced prompt sent to Claude**
   - Includes exact CSS positioning code
   - Shows proper `@page` rule syntax
   - Explains negative margin positioning

3. **Claude generates HTML with**
   - Properly positioned absolute-div headers
   - Properly positioned absolute-div footers
   - CSS @page rules for proper spacing
   - Content with sufficient top padding

4. **PuppeteerSharp converts to PDF**
   - PrintBackground: true renders all elements including positioned divs
   - CSS @page rules control page margins
   - Headers/footers appear on every page

## Testing the Fix

### Test Header/Footer Rendering

1. Create a dataset with:
   ```
   ReportHeader: "Sales Report - Q4 2024"
   ReportFooter: "Page 1 of 1 | Confidential"
   ```

2. Upload CSV and generate report

3. Check PDF - you should see:
   - Header at top of page with border
   - Footer at bottom of page with border
   - Content properly spaced between them

### Test Variable Replacement

1. Create a dataset system prompt with:
   ```
   "This report covers {{Region}} and focuses on {{Store}}."
   ```

2. Upload CSV with context:
   ```json
   {"Region": "Northeast", "Store": "ABC Windows"}
   ```

3. Check PDF - you should see:
   - "This report covers Northeast and focuses on ABC Windows."
   - NOT "This report covers {{Region}} and focuses on {{Store}}."

## Key Technical Details

### CSS Positioning Strategy
- Headers use `position: absolute; top: -1.1in;` to place above content
- Footers use `position: absolute; bottom: -1.1in;` to place below content
- Main content has `padding-top: 60px;` to prevent overlap
- All elements use `page-break-inside: avoid;` to prevent splitting across pages

### PuppeteerSharp Settings
- `PrintBackground: true` - CRITICAL for rendering positioned elements
- `DisplayHeaderFooter: false` - We manage header/footer positioning via CSS
- `Scale: 1.0` - Consistent 96 DPI rendering
- Viewport height: 1600px - Larger height for better layout calculation

### Variable Matching
- Supports `{{variable}}` format (no spaces)
- Supports `{{ variable }}` format (with spaces)
- Performs multiple passes to catch all variations
- Logs each substitution for debugging

## Debugging

If headers/footers or variables still don't appear:

1. **Enable debug logging** - Check application logs for substitution messages
2. **Check rendered HTML** - Look for absolute positioned divs in HTML source
3. **Verify dataset configuration** - Ensure ReportHeader/ReportFooter are set
4. **Verify context data** - Check that variables match placeholder names exactly
5. **Check PDF directly** - Use a PDF viewer to confirm (some editors may not show CSS positioning)

## Files Modified

- `src/vectorapp.Application/Configuration/Agents/ReportAgentExecutor.cs`
  - `GenerateHtmlReportAsync()` - Enhanced AI prompt
  - `MergeContextIntoPrompt()` - Better logging
  - `WrapReportWithHeaderAndFooter()` - Better logging and substitution
  - `ConvertHtmlToPdfAsync()` - Better viewport and logging
