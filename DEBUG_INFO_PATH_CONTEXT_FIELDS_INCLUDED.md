# ? DEBUG INFORMATION: Path Context Fields Now Included

## Status: Complete ?

**Build: Successful**

The new path context fields are now **included in the debug information** sent back to the client!

---

## What's Now Sent to Client

### 1. SessionDebugInfoDto - Session-Level Debug Info

When you query `/api/chat/session/{id}/debug`, you now get:

```json
{
  "sessionId": "guid-here",
  "createdAt": "2026-06-23T01:05:40.158Z",
  "lastActivityAt": "2026-06-23T01:05:46.516Z",
  "durationSeconds": 6,
  "state": "collecting",
  "activePath": "appointmentSchedulingPath",
  "customer": {
    "name": "Duffy Sweeney",
    "email": "duffy@example.com",
    "phone": null,
    "postalCode": null,
    "county": null,
    "appointmentStatus": "field_collecting"
  },
  "collectedFields": {
    "customerName": "Duffy Sweeney"
  },
  "metrics": {
    "totalExecutions": 1,
    "pathsExecuted": ["appointmentSchedulingPath"]
  }
}
```

### 2. DebugMetadataDto - Per-Response Debug Info

Each API response now includes these fields:

```json
{
  "debug": {
    "isDebugMode": true,
    "timestamp": "2026-06-23T01:05:46.516Z",
    "executionTimeMs": 42,
    "executedPath": "Appointment Scheduling",
    "activePath": "appointmentSchedulingPath",
    "activePathId": "appointmentSchedulingPath",
    "activePathName": "Appointment Scheduling",
    "currentFieldIndex": 0,
    "collectedFieldsJson": "{}",
    "collectedFields": {},
    "sessionState": "executing",
    "context": {
      "activePath": "appointmentSchedulingPath",
      "activePathName": "Appointment Scheduling",
      "currentFieldIndex": 0,
      "collectedFields": {},
      "appointmentStatus": "field_collecting"
    },
    "detectedIntent": "field_collection",
    "pathsEvaluated": ["Appointment Scheduling"],
    "conditionsPassed": 1,
    "conditionsFailed": 0
  }
}
```

---

## New Fields Added

### In SessionDebugInfoDto

| Field | Type | Purpose |
|-------|------|---------|
| `activePath` | string | Active path ID (was just `AppointmentStatus`) |
| `state` | string | "active", "collecting", "completed" (improved) |
| `customer` | CustomerInfoDto | NEW: Full customer info with path status |

### In DebugMetadataDto

| Field | Type | Purpose |
|-------|------|---------|
| `activePathId` | string | **NEW**: Which path is active |
| `activePathName` | string | **NEW**: Path's display name |
| `currentFieldIndex` | int? | **NEW**: Position in field collection |
| `collectedFieldsJson` | string | **NEW**: Raw JSON of collected data |
| `activePath` | string | (Improved to use ActivePathId) |

### In Context Dictionary

| Field | Value | Purpose |
|-------|-------|---------|
| `activePath` | "appointmentSchedulingPath" | **NEW**: Path ID |
| `activePathName` | "Appointment Scheduling" | **NEW**: Path name |
| `currentFieldIndex` | 0, 1, 2, ... | **NEW**: Field position |
| `collectedFields` | {...} | **NEW**: Accumulated fields |

---

## Example: Turn 1 Response

```json
{
  "messageText": "I'd be happy to help! Let me collect some information from you.\n\nWhat is your full name?",
  "success": true,
  "chatSessionId": "d36f508f-585a-4a29-7dfd-08decaffbf07",
  "debug": {
    "isDebugMode": true,
    "timestamp": "2026-06-23T01:05:40.158Z",
    "executionTimeMs": 28,
    "executedPath": "Appointment Scheduling",
    "activePath": "appointmentSchedulingPath",
    "activePathId": "appointmentSchedulingPath",
    "activePathName": "Appointment Scheduling",
    "currentFieldIndex": 0,
    "collectedFieldsJson": "{}",
    "detectedIntent": "field_collection",
    "sessionState": "executing",
    "context": {
      "activePath": "appointmentSchedulingPath",
      "activePathName": "Appointment Scheduling",
      "currentFieldIndex": 0,
      "appointmentStatus": "field_collecting"
    }
  }
}
```

---

## Example: Turn 2 Response

```json
{
  "messageText": "Thank you, Duffy! What is your email address?",
  "success": true,
  "chatSessionId": "d36f508f-585a-4a29-7dfd-08decaffbf07",
  "debug": {
    "isDebugMode": true,
    "timestamp": "2026-06-23T01:05:46.516Z",
    "executionTimeMs": 23,
    "executedPath": "Continue Field Collection",
    "activePath": "appointmentSchedulingPath",
    "activePathId": "appointmentSchedulingPath",
    "activePathName": "Appointment Scheduling",
    "currentFieldIndex": 1,
    "collectedFieldsJson": "{\"customerName\": \"Duffy Sweeney\"}",
    "collectedFields": {
      "customerName": "Duffy Sweeney"
    },
    "detectedIntent": "field_collection",
    "sessionState": "executing",
    "context": {
      "activePath": "appointmentSchedulingPath",
      "activePathName": "Appointment Scheduling",
      "currentFieldIndex": 1,
      "collectedFields": {
        "customerName": "Duffy Sweeney"
      }
    }
  }
}
```

---

## Key Information Available to Frontend

### Via Debug Response in Each Turn
- ? `activePathId` - Current path execution
- ? `activePathName` - Path's friendly name
- ? `currentFieldIndex` - Which field we're collecting (0 = first, 1 = second)
- ? `collectedFieldsJson` - Raw JSON string of all collected data
- ? `collectedFields` - Parsed fields dictionary
- ? `sessionState` - "active", "collecting", "completed"
- ? `detectedIntent` - "field_collection", "rag_search", etc.

### Via Session Debug API (`/api/chat/session/{id}/debug`)
- ? `activePath` - Active path ID
- ? `state` - "collecting" | "active" | "completed"
- ? `collectedFields` - All fields collected so far
- ? `customer` - Full customer information
- ? `metrics` - Execution statistics

---

## Using the Debug Info in Frontend

### Tracking Field Collection Progress
```javascript
// From debug response
const currentFieldIndex = response.debug.currentFieldIndex;
const totalFields = 6; // Known from your schema
const progress = ((currentFieldIndex + 1) / totalFields) * 100;
console.log(`Collecting field ${currentFieldIndex + 1} of ${totalFields} (${progress}%)`);
```

### Displaying Collected Data
```javascript
const collectedFields = response.debug.collectedFields;
console.log("Already collected:", Object.keys(collectedFields).join(", "));
// Output: "Already collected: customerName"
```

### Monitoring Path Execution
```javascript
const activePath = response.debug.activePathName;
const isCollecting = response.debug.detectedIntent === "field_collection";
console.log(`Active path: ${activePath}, Collecting: ${isCollecting}`);
```

### Verifying State Consistency
```javascript
// Verify path context is being maintained
const pathId = response.debug.activePathId;
const fieldIndex = response.debug.currentFieldIndex;
const collectedData = response.debug.collectedFieldsJson;

console.log(`Path: ${pathId}`);
console.log(`Field Index: ${fieldIndex}`);
console.log(`Collected Data: ${collectedData}`);

// All should be consistent across turns!
```

---

## Database vs Client

### What's Stored in Database (ChatSession)
- `ActivePathId` - Path identifier
- `ActivePathName` - Path display name
- `CurrentFieldIndex` - Position (0-based)
- `CollectedFieldsJson` - JSON string of collected data

### What's Sent to Client (Debug)
- `activePathId` - ? From ChatSession.ActivePathId
- `activePathName` - ? From ChatSession.ActivePathName
- `currentFieldIndex` - ? From ChatSession.CurrentFieldIndex
- `collectedFieldsJson` - ? From ChatSession.CollectedFieldsJson
- `collectedFields` - ? Parsed from CollectedFieldsJson

---

## Code Changes Made

### 1. WebChatDebugService.cs
- Updated `GetSessionDebugInfo()` to use new path context fields
- Added fallback logic for legacy `AppointmentNotes`
- Improved state detection based on path context
- Added new fields to sanitized context

### 2. DebugMetadataDto.cs
- Added `activePathId` property
- Added `activePathName` property
- Added `currentFieldIndex` property
- Added `collectedFieldsJson` property
- Improved `activePath` to use ActivePathId

---

## Frontend Can Now

? **Track which path is active** - Use `activePathId`
? **Know where in field collection** - Use `currentFieldIndex`
? **Display progress** - Calculate progress from field index
? **Show collected data** - Use `collectedFields` dictionary
? **Monitor state transitions** - Watch `sessionState` change
? **Detect intent** - Use `detectedIntent` field
? **Verify consistency** - Check all fields are populated

---

## Testing the Debug Info

### Via API Response (easiest)
Make a chat request and check the `debug` field:
```json
POST /api/chat/execute
{
  "datasetId": "...",
  "userMessage": "Can you schedule an appointment?"
}

// Response includes:
{
  "debug": {
    "activePathId": "appointmentSchedulingPath",
    "activePathName": "Appointment Scheduling",
    "currentFieldIndex": 0,
    "collectedFieldsJson": "{}"
  }
}
```

### Via Session Debug API
```
GET /api/chat/session/{sessionId}/debug

{
  "activePath": "appointmentSchedulingPath",
  "state": "collecting",
  "collectedFields": { "customerName": "..." }
}
```

---

## Summary

? **Path context fields are now included in debug info**
? **Both database and client have consistent data**
? **Frontend can track field collection progress**
? **All new fields are properly serialized to JSON**
? **Backward compatible with legacy `AppointmentNotes`**
? **Build successful**

**The system is now fully transparent for debugging and monitoring field collection!**

