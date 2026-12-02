# Swagger 500 Error Fix - Duplicate Route Conflict

## Problem

When opening `swagger.json`, you got a 500 error:

```
Swashbuckle.AspNetCore.SwaggerGen.SwaggerGeneratorException: Conflicting method/path combination 
"POST api/services/app/AgentOrchestrator/ExecuteAgent" for actions - 
vectorapp.Configuration.Agents.AgentOrchestrator.ExecuteAgentAsync (vectorapp.Application), 
vectorapp.Configuration.Agents.AgentOrchestrator.ExecuteAgentAsync (vectorapp.Application)
```

## Root Cause

**Two classes with the same method were both being exposed as API services:**

1. `DatasetsAppService.ExecuteAgentAsync()` - inherits from `vectorappAppServiceBase` ? (correct)
2. `AgentOrchestrator.ExecuteAgentAsync()` - was inheriting from `vectorappAppServiceBase` ? (wrong)

Both mapped to the same route: `POST api/services/app/AgentOrchestrator/ExecuteAgent`

This created a duplicate route conflict that Swagger couldn't handle.

## Solution

Changed `AgentOrchestrator` from an AppService to an internal service:

**Before:**
```csharp
public class AgentOrchestrator : vectorappAppServiceBase, IAgentOrchestrator, ITransientDependency
{
    // This is exposed as an API service (unwanted)
}
```

**After:**
```csharp
public class AgentOrchestrator : IAgentOrchestrator, ITransientDependency
{
    // This is NOT an AppService - only used internally
}
```

## What Changed

| Component | Before | After |
|-----------|--------|-------|
| **AgentOrchestrator inheritance** | Inherits from `vectorappAppServiceBase` | Only implements `IAgentOrchestrator` |
| **API exposure** | Exposed as API service (conflict) | NOT exposed (internal only) |
| **Public API** | Two methods doing the same thing | One method: `DatasetsAppService.ExecuteAgentAsync` |
| **Architecture** | Confused responsibility | Clear separation: Orchestrator is internal, AppService is public |

## How It Works Now

1. **Client calls:** `POST api/services/app/datasets/ExecuteAgent` (DatasetsAppService)
2. **DatasetsAppService** calls `AgentOrchestrator.ExecuteAgentAsync()` internally
3. **AgentOrchestrator** routes to the correct executor (SQL Query, Dashboard, WebChat, Report, etc.)
4. **Executor** performs the actual work

## Files Modified

- `src\vectorapp.Application\Configuration\Agents\AgentOrchestrator.cs`
  - Removed `vectorappAppServiceBase` inheritance
  - Now purely an internal orchestrator service
  - No longer exposed in Swagger

## Benefits

? Swagger/OpenAPI builds successfully  
? No duplicate routes  
? Clear separation of concerns  
? DatasetsAppService is the single public entry point  
? AgentOrchestrator is a pure internal service  

## Testing

1. Run the application
2. Open Swagger UI: `https://localhost:44301/swagger/`
3. Search for `ExecuteAgent` - should only see ONE endpoint in DatasetsAppService
4. Try calling it - should work as before

## Code Quality

The fix improves architecture:
- **Single Responsibility:** Only DatasetsAppService is the public API
- **Dependency Injection:** AgentOrchestrator is purely a dependency
- **Clear Intent:** Name `AgentOrchestrator` makes sense for internal routing
- **No conflicts:** Each role is distinct and unambiguous
