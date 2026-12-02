# Swagger 500 Error - Diagnostic & Fix Guide

## Problem
Getting HTTP 500 error when accessing `/swagger/v1/swagger.json`

## Root Causes
Swagger generation fails when:
1. A DTO contains a type that Swagger can't serialize (like `float[]` embeddings)
2. A complex generic type isn't handled properly
3. A Swagger filter throws an unhandled exception
4. Circular dependencies in DTOs
5. Custom value converters aren't Swagger-compatible

## What I Fixed

### 1. **Hardened Swagger Filters**
All filters now have try-catch blocks:
- `SwaggerOperationFilter.cs` - Added exception handling
- `SwaggerEnumSchemaFilter.cs` - Added exception handling
- `SwaggerEnumParameterFilter.cs` - Added exception handling

### 2. **Fixed Startup Configuration**
- Added try-catch in `ConfigureSwagger` method
- Added file existence checks for XML files
- Better error logging

## Next Steps to Diagnose

### Step 1: Enable Swagger Details
Add this to `appsettings.json` to disable custom filters temporarily:
```json
"Swagger": {
  "ShowSummaries": false
}
```

### Step 2: Check Browser Developer Tools
1. Open F12 Developer Tools
2. Go to Network tab
3. Look at the `/swagger/v1/swagger.json` request
4. Click on it and see the Response tab
5. **Copy the exact error message**

### Step 3: Stop the debugger and Rebuild
```bash
dotnet clean
dotnet build
```

Then restart IIS Express (F5).

### Step 4: Check if Embeddings are the Issue
If you see errors related to `EmbeddingVector` or `float[]`:
- This is because Swagger can't serialize vectors
- The fix is to hide that field from Swagger:

**In your KnowledgeChunkDto:**
```csharp
using System.ComponentModel.DataAnnotations.Schema;

public class KnowledgeChunkDto
{
    // ... other properties
    
    [NotMapped]  // Hide from Swagger
    public float[] EmbeddingVector { get; set; }
}
```

### Step 5: Check for Circular References
If DTOs reference each other:
```csharp
// BAD - Circular reference
public class DatasetDto
{
    public List<KnowledgeChunkDto> Chunks { get; set; }  // ? Swagger can't handle
}

public class KnowledgeChunkDto
{
    public DatasetDto Dataset { get; set; }  // ? Circular
}
```

**Fix:** Use IDs instead of navigation properties in DTOs:
```csharp
// GOOD
public class DatasetDto
{
    public Guid Id { get; set; }
    // Don't include the Chunks list in DTO
}

public class KnowledgeChunkDto
{
    public Guid DatasetId { get; set; }  // ? Use ID instead
    // Don't include Dataset property
}
```

## How to Get the Actual Error

### Option A: Check Application Logs
```bash
# Look in this directory for log files
C:\Users\duffy\source\repos\vectorapp\aspnet-core\src\vectorapp.Web.Host\App_Data\Logs\
```

### Option B: Add Detailed Error Handler
Edit `Startup.cs` Configure method:
```csharp
if (env.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseHsts();
}
```

This should show detailed errors for 500 responses.

### Option C: Use Postman or curl
```bash
curl -v https://localhost:44301/swagger/v1/swagger.json
```

This will show the exact error response.

## Common Issues & Solutions

| Error | Solution |
|-------|----------|
| "Cannot get element of type X" | Hide field with `[NotMapped]` or `[IgnoreDataMember]` |
| "Circular reference" | Remove navigation properties from DTOs, use IDs |
| "Type is not IEnumerable" | Check for custom collection types, may need custom schema |
| "VectorConverter not found" | Add `[JsonIgnore]` on EmbeddingVector |

## Workaround: Temporarily Disable Swagger

If you need to get the app running while debugging:

Edit `WebConsts.cs`:
```csharp
public static bool SwaggerUiEnabled = false;  // ? Change to false
```

Then rebuild. The app will run, but Swagger will be unavailable until fixed.

## Testing the Fix

Once you make changes:
1. **Stop debugging** (Shift+F5)
2. **Clean** (Build ? Clean Solution)
3. **Rebuild** (Build ? Rebuild Solution)
4. **Run** (F5)
5. **Test Swagger**: https://localhost:44301/swagger

## Files Modified for This Fix
- `src\vectorapp.Web.Core\Swagger\SwaggerOperationFilter.cs` ?
- `src\vectorapp.Web.Core\Swagger\SwaggerEnumSchemaFilter.cs` ?
- `src\vectorapp.Web.Core\Swagger\SwaggerEnumParameterFilter.cs` ?
- `src\vectorapp.Web.Host\Startup\Startup.cs` ?

## Next Steps
1. **Try hot reload first** - You may not need to restart
2. **If that doesn't work** - Do a full clean/rebuild/restart
3. **If still broken** - Follow the diagnostic steps above to get the actual error message
4. **Share the error** - Once you have the error from `/swagger/v1/swagger.json`, I can provide a targeted fix

---

**Status**: ? Hardening complete - Ready for testing
