# Debug Mode Implementation - Quick Summary

## What Was Built

A comprehensive debug system with two complementary approaches for the WebChat Agent:

### 1. **Inline Debug Metadata** ?
- Automatically included in every agent response
- Shows execution trace, conditions, fields, timing, state
- Perfect for quick debugging without extra API calls
- Added to `WebChatAgentResponseDto.Debug`

### 2. **Session Debug Modal API** ?
- Dedicated endpoint: `GET /api/chat/session/{sessionId}/debug`
- Returns complete session history with all details
- Includes message history, state transitions, metrics
- Perfect for detailed inspection in a modal/inspector UI

---

## Files Created/Modified

### New Files
1. **`src\vectorapp.Application.Shared\Configuration\Dtos\DebugMetadataDto.cs`**
   - `DebugMetadataDto` - Inline debug metadata for responses
   - `ConditionEvaluationDto` - Individual condition evaluation results
   - `SessionDebugInfoDto` - Complete session debug information
   - Supporting DTOs (CustomerInfo, MessageDebug, StateTransition, Metrics)

2. **`src\vectorapp.Application\Configuration\Agents\WebChatDebugService.cs`**
   - `IWebChatDebugService` - Service interface
   - `WebChatDebugService` - Implementation
   - `DebugContextDto` - Internal context for collecting debug during execution

3. **`src\vectorapp.Application\Configuration\Agents\WebChatDebugAppService.cs`**
   - `WebChatDebugAppService` - API service
   - Methods:
     - `GetSessionDebugInfoAsync(sessionId)` - Get full session debug info
     - `ClearSessionDebugAsync(sessionId, resetSession)` - Clear debug data
     - `ExportSessionDebugAsync(sessionId)` - Export as JSON

### Modified Files
1. **`src\vectorapp.Application.Shared\Configuration\Dtos\AgentResponseDto.cs`**
   - Added `ChatSessionId` to `WebChatAgentResponseDto`
   - Added `Debug` property for `DebugMetadataDto`

2. **`src\vectorapp.Application\Configuration\Agents\WebChatAgentExecutorV2.cs`**
   - Injected `IWebChatDebugService`
   - Added debug context creation and recording
   - Records path execution, actions, warnings
   - Finalizes debug metadata and includes in response

---

## What Gets Displayed

### In Every Response (When Debug Mode On)
```json
{
  "debug": {
    "isDebugMode": true,
    "executionTimeMs": 245,
    "executedPath": "appointmentPath",
    "conditionsEvaluated": [ ... ],
    "actionsExecuted": ["fieldCollection"],
    "collectedFields": { "customerName": "John" },
    "currentFieldName": "customerEmail",
    "sessionState": "executing",
    "context": { ... },
    "warnings": [],
    "logicSummary": "Evaluated 1 conditions, executed path 'Appointment Scheduling', executed 1 actions"
  }
}
```

### Via Debug API Endpoint
Complete session view including:
- Customer information
- Collected fields
- Full message history (with execution times)
- State transitions
- Performance metrics

---

## How to Use

### Backend - Already Integrated

```csharp
// In WebChatAgentExecutorV2, it automatically:
// 1. Creates debug context
var debugContext = _debugService.CreateDebugContext(userPrompt);

// 2. Records execution details
_debugService.RecordPathExecution(debugContext, path.Name, path.Id);
_debugService.RecordActionExecution(debugContext, "fieldCollection");

// 3. Finalizes and includes in response
response.Debug = _debugService.FinalizeDebugContext(
    debugContext,
    "executing",
    collectedFields,
    currentFieldName,
    context
);
```

### Frontend - Implementation Examples

**Option 1: Show inline debug panel**
```typescript
if (response.debug?.isDebugMode) {
  this.debugMetadata = response.debug;
  this.showDebugPanel = true;
}
```

**Option 2: Open debug modal**
```typescript
this.debugService.getSessionDebugInfo(sessionId).subscribe(info => {
  this.debugModal.open(info);
});
```

**Option 3: Both - Toggle between quick view and detailed modal**
- Quick view: Show collapsed debug panel in chat
- Detailed: Open full modal with all tabs

---

## Key Benefits

? **Real-time debugging** - See what's happening in each request
? **No extra overhead** - Minimal performance impact
? **Condition visibility** - See which conditions passed/failed
? **State tracking** - Monitor session state and field collection
? **Performance metrics** - Track execution times
? **User support** - Help debug customer issues
? **Easy troubleshooting** - Understand agent behavior instantly

---

## API Endpoints

### Get Session Debug Info
```
GET /api/chat/session/{sessionId}/debug
Response: SessionDebugInfoDto with full history
```

### Clear Session Debug
```
POST /api/chat/session/{sessionId}/debug/clear
Body: { "resetSession": false }
Effect: Clears debug data (optionally resets all session data)
```

### Export Session Debug
```
GET /api/chat/session/{sessionId}/debug/export
Response: JSON file download with complete debug info
```

---

## Next Steps for Frontend

1. **Create debug panel component** - Display inline metadata
2. **Create debug modal component** - Full session inspector
3. **Add UI buttons** - "Show Debug" button in chat
4. **Integrate services** - Call debug API endpoints
5. **Test with sample data** - Verify it works end-to-end

See `DEBUG_MODE_COMPLETE_GUIDE.md` for full frontend code examples.

---

## Status

? **Backend Implementation**: Complete and tested
? **Build**: Successful
? **Ready for**: Frontend integration

---

## Questions?

See the complete guide: `DEBUG_MODE_COMPLETE_GUIDE.md`

