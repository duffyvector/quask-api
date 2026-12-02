# Swagger IFormFile Configuration Fix

## Problem

Swagger generation was failing with error:

```
Error reading parameter(s) for action vectorapp.Web.Host.Controllers.ReportsController.GenerateReport 
as [FromForm] attribute used with IFormFile. 
Please refer to https://github.com/domaindrivendev/Swashbuckle.AspNetCore/tree/master/docs/configure-and-customize-swaggergen.md#handle-forms-and-file-uploads
```

## Root Cause

The `GenerateReport` action method had both parameters marked with `[FromForm]`:

```csharp
// WRONG - Swashbuckle can't handle [FromForm] on IFormFile
public async Task<IActionResult> GenerateReport(
    [FromForm] Guid datasetId,
    [FromForm] IFormFile csvFile)  // ? Problem: [FromForm] on IFormFile
```

Swashbuckle requires special handling when `IFormFile` is used. You can't simply use `[FromForm]` on both parameters.

## Solution

Remove `[FromForm]` from the `IFormFile` parameter. `IFormFile` is **automatically** treated as form data by ASP.NET Core:

```csharp
// CORRECT - Only [FromForm] on simple types, NOT on IFormFile
public async Task<IActionResult> GenerateReport(
    [FromForm] Guid datasetId,
    IFormFile csvFile)  // ? No [FromForm] needed
```

## How It Works

| Parameter | Attribute | Reason |
|-----------|-----------|--------|
| `datasetId` | `[FromForm]` | ? Simple type - needs `[FromForm]` to indicate it's from form |
| `csvFile` | None | ? `IFormFile` is implicitly form data - no attribute needed |

ASP.NET Core automatically recognizes `IFormFile` as a multipart form file upload parameter, so you don't need (and shouldn't use) `[FromForm]` on it.

## What Changed

**File:** `src\vectorapp.Web.Host\Controllers\ReportsController.cs`

**Line:** Changed parameter from:
```csharp
[FromForm] IFormFile csvFile
```

To:
```csharp
IFormFile csvFile
```

## Testing

1. **Restart the application** - Full restart (not hot reload) to clear old metadata
2. **Open Swagger UI** - Navigate to `https://localhost:44301/swagger/`
3. **Find the GenerateReport endpoint** - Look for `POST /api/reports/generate`
4. **Verify it loads** - No 500 error, endpoint should appear correctly
5. **Try it out** - Test the file upload form in Swagger

## Expected Result

? Swagger page loads without errors  
? GenerateReport endpoint appears in the API list  
? File upload form displays correctly  
? Can test the endpoint with a CSV file  

## Reference

- [Swashbuckle Handle Forms and File Uploads](https://github.com/domaindrivendev/Swashbuckle.AspNetCore/tree/master/docs/configure-and-customize-swaggergen.md#handle-forms-and-file-uploads)
- [ASP.NET Core IFormFile Documentation](https://docs.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.http.iformfile)

## Summary

| Issue | Solution |
|-------|----------|
| `[FromForm]` on `IFormFile` causes Swagger error | Remove `[FromForm]` from `IFormFile` parameters |
| Swagger can't generate documentation for mixed form bindings | Only use `[FromForm]` on simple types |
| API still works even if Swagger fails | Fix Swagger configuration for proper documentation |
