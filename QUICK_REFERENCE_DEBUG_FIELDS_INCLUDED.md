# ? QUICK REFERENCE: Debug Fields Now Available

## ? Answer: YES - Fields Are Now in Debug Info

All new path context fields are included in the debug information sent to the client.

---

## New Fields in Each Response

| Field | Type | Example | Use |
|-------|------|---------|-----|
| `activePathId` | string | "appointmentSchedulingPath" | Know which path is active |
| `activePathName` | string | "Appointment Scheduling" | Display path name |
| `currentFieldIndex` | int | 0, 1, 2, ... | Track field progress |
| `collectedFieldsJson` | string | "{...}" | Raw field data |
| `collectedFields` | dict | {"name": "..."} | Parsed field data |

---

## In API Response

```json
{
  "messageText": "What is your email?",
  "debug": {
    "activePathId": "appointmentSchedulingPath",
    "activePathName": "Appointment Scheduling",
    "currentFieldIndex": 1,
    "collectedFieldsJson": "{\"customerName\": \"Duffy Sweeney\"}",
    "collectedFields": {"customerName": "Duffy Sweeney"}
  }
}
```

---

## Data Flow

```
Database        ? Context        ? Debug         ? Client
(ChatSession)     (Dictionary)     (MetadataDto)    (JSON)

ActivePathId    ? activePath      ? activePathId   ? debug.activePathId ?
ActivePathName  ? activePathName   ? activePathName ? debug.activePathName ?
CurrentFieldIdx ? currentFieldIdx  ? currentFieldIdx ? debug.currentFieldIndex ?
CollectedFieldsJson ? collectedFields ? collectedFieldsJson ? debug.collectedFieldsJson ?
                                                    ? debug.collectedFields ?
```

---

## Files Modified

? `WebChatDebugService.cs`
? `DebugMetadataDto.cs`
? Build: Successful

---

## What Changed

### WebChatDebugService
- Updated `GetSessionDebugInfo()` to use new fields
- Updated `SanitizeContext()` to include new fields
- Added fallback for legacy `AppointmentNotes`

### DebugMetadataDto
- Added `activePathId` property
- Added `activePathName` property
- Added `currentFieldIndex` property
- Added `collectedFieldsJson` property

---

## Frontend Can Now

? Track which path is active
? Show field collection progress
? Display collected data
? Monitor state changes
? Debug field collection flow

---

## Testing

```bash
# Restart app
dotnet run

# Make a request - check debug field in response
POST /api/chat/execute
{
  "userMessage": "Schedule appointment",
  "datasetId": "..."
}

# Response includes:
{
  "debug": {
    "activePathId": "...",          // NEW ?
    "activePathName": "...",        // NEW ?
    "currentFieldIndex": 0,         // NEW ?
    "collectedFieldsJson": "...",   // NEW ?
    ...
  }
}
```

---

## Summary

- ? Database fields stored
- ? Debug info includes fields
- ? Client receives complete data
- ? Build successful

**Ready for frontend development!**

