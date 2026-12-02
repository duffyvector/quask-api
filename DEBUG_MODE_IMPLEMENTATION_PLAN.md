# WebChat Agent Debug Mode Implementation

## Overview

Two-tier debugging system:
1. **Inline Debug Metadata** - Included in every agent response when debug mode is on
2. **Session Debug Modal API** - Dedicated endpoint for detailed session inspection

---

## Architecture

### Response with Debug Metadata (Always Available)
```json
{
  "messageText": "What is your full name?",
  "chatSessionId": "guid",
  "success": true,
  "debug": {
    "isDebugMode": true,
    "executedPath": "appointmentPath",
    "executionTime": 245,
    "conditionsEvaluated": [
      { "type": "in", "target": "userInputLower", "result": true }
    ],
    "collectedFields": { "customerName": "John Smith" },
    "nextField": "customerEmail",
    "sessionState": "field_collecting",
    "context": { "sessionId": "...", "customerName": "..." }
  }
}
```

### Session Debug Modal API (On Demand)
```http
GET /api/chat/session/{sessionId}/debug
? Returns complete session state with full history
```

---

## Implementation

Let me create the necessary files:
