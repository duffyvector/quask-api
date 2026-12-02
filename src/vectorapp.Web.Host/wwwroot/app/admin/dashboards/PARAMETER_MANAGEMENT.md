# Dashboard Parameter Management System

## Overview

This document describes the complete parameter management system for the MyDashboard page. The system allows users to:

- **Save parameter defaults** in localStorage (persistent across sessions)
- **Override with session parameters** in sessionStorage (takes precedence, session-only)
- **Share dashboard state** via encoded URL parameters
- **Manage custom/dynamic parameters** defined per dashboard
- **Render Handlebars templates** with data and parameters

## Architecture

### Parameter Precedence (Highest to Lowest)

```
1. sessionStorage (Session-specific overrides)  ? Current session only, takes precedence
2. localStorage (User's saved defaults)         ? Persistent across sessions
3. Component defaults                            ? Hardcoded fallbacks
```

### Components

#### 1. **DashboardParameterService** (`dashboard-parameter.service.ts`)

Manages all parameter storage and retrieval with proper precedence.

**Key Methods:**

```typescript
// Get all parameters (merged, session takes precedence)
getParameters(): DashboardParameters

// Get specific parameter with fallback
getParameter(key: string, defaultValue?: any): any

// Set parameter (persistent by default, can be session-only)
setParameter(key: string, value: any, isSessionOnly: boolean = false): void

// Set multiple parameters at once
setParameters(params: DashboardParameters, isSessionOnly: boolean = false): void

// Override for this session only (takes precedence)
setSessionParameters(params: DashboardParameters): void

// Get formatted parameters for API calls
getApiInputParameters(): any

// Export/import for sharing
exportParameters(): string
importParameters(encoded: string, isSessionOnly: boolean = true): boolean

// Clear overrides or all parameters
clearSessionParameters(): void
clearAllParameters(): void
```

#### 2. **DashboardViewComponent** (`dashboard.component.ts`)

Main component managing dashboard and panels with parameter binding.

**Key Features:**

- Loads parameters on init (session > defaults)
- Debounces parameter changes (500ms)
- Manages multiple panel data requests
- Integrates Handlebars rendering
- Tracks loading states per panel

**Key Methods:**

```typescript
// Parameter changes (persistent)
onParameterChange(paramName: string, value: any): void

// Session-only override
onSessionParameterChange(paramName: string, value: any): void

// Custom parameter changes
onCustomParameterChange(paramName: string, value: string, isSessionOnly: boolean = false): void

// Save current as new defaults
saveAsDefaults(): void

// Generate shareable URL
shareCurrentState(): void

// Reset to saved defaults
resetToDefaults(): void

// Check if session changes exist
hasSessionChanges(): boolean

// Render Handlebars with data
renderHandlebarsTemplate(template: string, panelData: any[]): SafeHtml
```

#### 3. **HandlebarsRenderService** (`handlebars-render.service.ts`)

Renders Handlebars templates with custom helpers and data formatting.

**Custom Helpers Available:**

```handlebars
{{currency value "USD"}}              ? Formats as currency
{{number value 2}}                    ? Formats with decimals
{{percentage value 2}}                ? Converts to percentage
{{formatDate date}}                   ? Formats date
{{add a b}}                           ? Arithmetic operations
{{multiply a b}}
{{ifEquals a b}}                      ? Conditional logic
{{ifGreaterThan a b}}
{{uppercase value}}                   ? String operations
{{lowercase value}}
{{capitalize value}}
{{json value}}                        ? JSON stringify
```

#### 4. **Storage Layer**

**localStorage (Persistent):**
```json
{
  "dashboard_params": {
    "month": 3,
    "year": 2025,
    "startDate": "2025-01-01",
    "endDate": "2025-03-31",
    "customParams": {
      "Region": "West",
      "Department": "Sales"
    }
  }
}
```

**sessionStorage (Session-Only):**
```json
{
  "session_dashboard_params": {
    "month": 4,
    "customParams": {
      "Region": "East"
    }
  }
}
```

**Merged Result (Session takes precedence):**
```json
{
  "month": 4,              // From session (overrides localStorage)
  "year": 2025,            // From localStorage
  "startDate": "2025-01-01",
  "endDate": "2025-03-31",
  "customParams": {
    "Region": "East",      // From session
    "Department": "Sales"   // From localStorage
  }
}
```

## Usage Examples

### Example 1: Load Dashboard with Saved Parameters

```typescript
// In dashboard.component.ts ngOnInit():

// Parameters are automatically loaded with proper precedence:
// 1. sessionStorage (if user opened shared link)
// 2. localStorage (user's saved defaults)
// 3. Component defaults (today's date, current month/year)

this.loadSavedParameters(); // Loads merged parameters
this.loadDashboard();       // Gets dashboard structure
this.refreshPanelData();    // Loads data with current parameters
```

### Example 2: User Changes a Filter

```typescript
// User changes month from March to April

onParameterChange('month', 4);
// ?
// This calls parameterService.setParameter('month', 4, false)
// ?
// Saves to localStorage (persistent default)
// ?
// Emits observable ? refreshPanelData()
// ?
// All panels reload with new month value
```

### Example 3: Temporary Session Override

```typescript
// Manager wants to temporarily view different data
// without changing their saved defaults

onSessionParameterChange('startDate', new Date('2025-06-01'));
// ?
// Saves to sessionStorage (session-only)
// ?
// Takes precedence over localStorage defaults
// ?
// Next page refresh: sessionStorage is loaded first
// ?
// When browser closes: sessionStorage clears
//   (user's localStorage defaults remain)
```

### Example 4: Share Dashboard State

```typescript
// Generate shareable link with current parameters
shareCurrentState();
// ?
// Exports all parameters as Base64: "eyJtb250aCI6NCwiY3VzdG9tUGFyYW1zIjp7IlJlZ2lvbiI6IkVhc3QifX0="
// ?
// URL: "https://app.com/dashboard/123?state=eyJtb250aCI6NC4uLiJ9"
// ?
// Colleague receives link
// ?
// ngOnInit() detects shared state parameter
// ?
// Loads as sessionStorage (temporary, takes precedence)
// ?
// Sees the shared parameters without affecting their defaults
```

### Example 5: Custom Parameters

```typescript
// Dashboard has dynamic parameters: Region, Department

// In template:
onCustomParameterChange('Region', 'West', false); // Persistent
onCustomParameterChange('Department', 'Sales', false); // Persistent

// Service stores as:
localStorage['dashboard_params'] = {
  customParams: {
    Region: 'West',
    Department: 'Sales'
  }
}

// Sent to API as:
{
  dynamicParameterValues: '{"Region":"West","Department":"Sales"}'
}
```

### Example 6: Render Handlebars Template

```typescript
// In dashboard component template:
<div [innerHTML]="renderHandlebarsTemplate(panel.panel?.template, panel.panelData)"></div>

// In template (e.g., custom HTML):
<h3>{{ panel.title }}</h3>
<table>
  <tr>
    <th>Product</th>
    <th>Revenue</th>
    <th>Growth</th>
  </tr>
  {{#each data}}
  <tr>
    <td>{{ this.Product }}</td>
    <td>{{ currency this.Revenue "USD" }}</td>
    <td>{{ percentage this.Growth 2 }}</td>
  </tr>
  {{/each}}
</table>
```

## Flow Diagrams

### Initial Load Flow

```
ngOnInit()
    ?
Load from URL query param (state) ?
    ?? YES ? importParameters(state, true) ? sessionStorage
    ?? NO ? continue
    ?
loadSavedParameters()
    ?? Check sessionStorage (session_dashboard_params)
    ?? Check localStorage (dashboard_params)
    ?? Merge with session taking precedence
    ?
loadDashboard() ? getDashboardWithDetails()
    ?? Get dashboard structure
    ?? Get panels
    ?? Extract dynamic parameter definitions
    ?
refreshPanelData()
    ?? For each panel:
    ?   ?? buildPanelDataInput()
    ?       ?? Send to getPanelDataAsync() with current parameters
    ?? Update panel.panelData
```

### Parameter Change Flow

```
User changes filter
    ?
onParameterChange() or onSessionParameterChange()
    ?
setParameter() with isSessionOnly flag
    ?
Save to localStorage or sessionStorage
    ?
Emit parameters$ observable
    ?
Component loads updated parameters
    ?
refreshPanelData()
    ?
Send API requests with new parameters
    ?
Update panel display
```

## API Integration

### Backend expects `GetPanelPrompDataInputDto`:

```csharp
public class GetPanelPrompDataInputDto
{
    public Guid? PanelId { get; set; }
    public int? Month { get; set; }
    public int? Year { get; set; }
    public DateTime? DataDate { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string DynamicParameterValues { get; set; } // JSON
}
```

### Frontend builds and sends:

```typescript
const input = {
  panelId: '550e8400-e29b-41d4-a716-446655440000',
  month: 4,
  year: 2025,
  dataDate: null,
  startDate: '2025-01-01T00:00:00Z',
  endDate: '2025-03-31T23:59:59Z',
  dynamicParameterValues: '{"Region":"West","Department":"Sales"}'
};

this.panelService.getPanelDataAsync(input).subscribe(...);
```

## Storage Limits & Cleanup

### localStorage (Persistent)
- **Limit**: 5-10MB per domain
- **Cleanup**: Manual via `clearAllParameters()` or browser settings
- **Use for**: User's saved defaults

### sessionStorage (Session-Only)
- **Limit**: 5-10MB per domain (usually same as localStorage)
- **Cleanup**: Automatic when tab closes
- **Use for**: Temporary session overrides

### URL Parameters (Shared State)
- **Limit**: 2000-4000 characters depending on browser
- **Encoding**: Base64 to handle special characters
- **Use for**: Shareable links

## Best Practices

1. **Default Values**: Always provide sensible defaults (today's date, current month/year)
2. **Debouncing**: Parameter changes are debounced (500ms) to avoid excessive API calls
3. **Session Priority**: sessionStorage always takes precedence - perfect for temporary overrides
4. **Share Without Modifying**: Shared links use sessionStorage, so user's defaults remain unchanged
5. **Clear Session**: "Reset to Defaults" button clears sessionStorage and reloads from localStorage
6. **Handlebars Safety**: Templates are sanitized to prevent XSS attacks

## Troubleshooting

### Parameters not persisting
- Check browser's localStorage/sessionStorage quota
- Clear browser cache and storage
- Check browser privacy settings

### Session parameters not taking precedence
- Verify `isSessionOnly` parameter is `true`
- Check sessionStorage in DevTools
- Reload page to verify precedence

### Shared link not working
- Verify URL has `?state=` parameter
- Check Base64 encoding of parameters
- Test URL in new incognito window

### Handlebars rendering issues
- Check template syntax in browser console
- Verify data structure matches template variables
- Test helpers individually

## Security Considerations

1. **XSS Protection**: All Handlebars output is sanitized
2. **SQL Injection**: Parameters are passed as SQL command parameters (no concatenation)
3. **URL Encoding**: Shared links use Base64 encoding
4. **localStorage**: Accessible to any script on same origin - avoid storing sensitive data
5. **sessionStorage**: Same-origin policy applies

## Performance Optimization

- **Debounced Changes**: 500ms debounce prevents excessive API calls
- **Panel-Level Loading**: Each panel loads independently with loading indicator
- **Lazy Loading**: Panels only load when needed
- **Caching**: Browser caches panel data within the session

---

**Version**: 1.0  
**Last Updated**: 2025-04-25  
**Maintained by**: VectorApp Development Team
