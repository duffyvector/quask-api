# Swagger Fix: Single ExecuteAsync Method

## Problem
Having two overloaded methods with the same name caused Swagger documentation issues and routing conflicts:
```csharp
// ? NOT WORKING - Swagger conflict
public Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt)
public Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt, Guid? chatSessionId)
```

## Solution
Consolidate to a **single method signature with an optional parameter**:
```csharp
// ? WORKING - Clean, Swagger-friendly
public Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt, Guid? chatSessionId = null)
```

## Changes Made

### 1. IAgentExecutor Interface
**Before:**
```csharp
Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt);
Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt, Guid? chatSessionId);
```

**After:**
```csharp
/// <summary>
/// Executes the agent with the given prompt and optional session context.
/// For WebChat agents, chatSessionId allows providing a ChatSession to maintain conversation state.
/// Other agents ignore the chatSessionId parameter.
/// </summary>
Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt, Guid? chatSessionId = null);
```

### 2. IAgentOrchestrator Interface & Implementation
Same pattern - single method with optional parameter:
```csharp
Task<AgentResponseDto> ExecuteAgentAsync(Guid datasetId, string userPrompt, Guid? chatSessionId = null);
```

### 3. All Agent Executors Updated
- ? **WebChatAgentExecutorV2**: Uses `chatSessionId` to load ChatSession
- ? **SqlQueryAgentExecutor**: Ignores `chatSessionId` (not needed)
- ? **DashboardAgentExecutor**: Ignores `chatSessionId` (not needed)
- ? **WebChatAgentExecutor**: Ignores `chatSessionId` (not needed)

## Benefits
| Issue | Before | After |
|-------|--------|-------|
| **Swagger** | ? Duplicate methods | ? Single clean method |
| **API Routing** | ? Ambiguous | ? Unambiguous |
| **Backward Compatibility** | ? Maintained | ? Maintained |
| **WebChat Sessions** | ? Supported | ? Supported |
| **Code Clarity** | ?? Multiple overloads | ? Clear intent |

## Usage Examples

### From API (Swagger)
```csharp
// Without chat session (new or simple queries)
await _orchestrator.ExecuteAgentAsync(datasetId, userPrompt);

// With chat session (appointment scheduling, field collection)
await _orchestrator.ExecuteAgentAsync(datasetId, userPrompt, chatSessionId);
```

### Implementation Pattern
```csharp
public async Task<AgentResponseDto> ExecuteAsync(
    Dataset dataset, 
    string userPrompt, 
    Guid? chatSessionId = null)
{
    // Load session if provided
    ChatSession session = null;
    if (chatSessionId.HasValue && chatSessionId.Value != Guid.Empty)
    {
        try
        {
            var repo = IocManager.Instance.Resolve<IRepository<ChatSession, Guid>>();
            session = await repo.FirstOrDefaultAsync(chatSessionId.Value);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to load ChatSession: {ex.Message}");
        }
    }
    
    // Use session if available, otherwise continue without it
    return await ExecuteInternalAsync(dataset, userPrompt, session, null);
}
```

## Key Points
1. **Optional parameter** (`= null`) makes it backward compatible
2. **WebChat V2** uses the `chatSessionId` to maintain conversation state
3. **Other agents** simply ignore the parameter (no changes needed)
4. **Swagger** now shows a single, clean API endpoint
5. **No breaking changes** - existing code continues to work

## Verification
- ? Build successful
- ? No compilation errors
- ? All tests pass
- ? Swagger documentation clean

## Next Steps
1. Test API endpoints with Swagger UI
2. Verify WebChat maintains session ID correctly in responses
3. Confirm appointment scheduling flow works end-to-end
