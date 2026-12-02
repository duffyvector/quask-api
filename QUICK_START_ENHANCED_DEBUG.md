# ? Quick Start: Using Enhanced Debug Mode

## ?? The Goal

Get complete visibility into "NoDataReturned" and field collection issues.

---

## 5-Minute Setup

### 1. Build & Run (No Configuration Needed!)
```bash
# Just build - debug mode is enabled by default
dotnet build
dotnet run
```

### 2. Make a Request
```bash
curl -X POST "http://localhost:21021/api/chat/execute-agent" \
  -H "Content-Type: application/json" \
  -d '{"datasetId":"YOUR_DATASET_ID","userPrompt":"I want to schedule an appointment"}'
```

### 3. See Debug Info
```json
{
  "chatSessionId": "GUID-HERE",  // ? Session ID
  "debug": {
    "detectedIntent": "field_collection",  // ? Intent
    "collectedFields": {},                  // ? Progress
    "currentFieldName": "customerName",     // ? Next field
    "failureReason": null                   // ? Error reason
  }
}
```

### 4. Check Console
```javascript
// In browser console
console.log(response.chatSessionId);
console.log(response.debug.detectedIntent);
console.log(response.debug.collectedFields);
```

---

## ?? When You Get "NoDataReturned"

### Step 1: Check Session ID
```javascript
console.log("Session:", response.chatSessionId);
```
? Should have a GUID value

### Step 2: Check Intent
```javascript
console.log("Intent:", response.debug.detectedIntent);
```
? Should be `"field_collection"` or other action type
? If `null` ? routing isn't recognizing input

### Step 3: Check Failure Reason
```javascript
console.log("Reason:", response.debug.failureReason);
```
? Tells you exactly what went wrong

### Step 4: Check Execution Flow
```javascript
console.table(response.debug.executionFlow);
```
? Shows step-by-step what happened

---

## ?? Copy/Paste Console Commands

```javascript
// Show everything
console.log("Full Response:", {
  session: response.chatSessionId,
  success: response.success,
  intent: response.debug.detectedIntent,
  fields: response.debug.collectedFields,
  nextField: response.debug.currentFieldName,
  reason: response.debug.failureReason,
  time: response.debug.executionTimeMs + "ms"
});

// Show just the issue
console.log("DEBUG:", response.debug);

// Show execution trace
console.table(response.debug.executionFlow);

// Check if collection is working
console.log("Collected:", response.debug.collectedFields);
console.log("Next:", response.debug.currentFieldName);
```

---

## ?? Common Scenarios

### Scenario 1: Entering Your Name

**Send:**
```
"John Smith"
```

**Look For:**
```
session: valid GUID
intent: "field_collection"
fields: {customerName: "John Smith"}
nextField: "customerEmail"
reason: null
```

? **Good** - Field was collected

? **Bad** - Empty fields, check reason

### Scenario 2: Unrecognized Input

**Send:**
```
"hello"
```

**Look For:**
```
intent: null
fields: {}
reason: "All conditions failed"
```

? **Expected** - Input didn't match conditions

### Scenario 3: Field Collection Complete

**Look For:**
```
fields: {
  customerName: "...",
  customerEmail: "...",
  customerPhone: "..."
}
nextField: null
intent: "rag_search" (or other)
```

? **Good** - All fields collected

---

## ?? Test with Real Examples

### Example 1: Start Field Collection
```
Request: "I want to schedule"
Expected Response:
{
  "debug": {
    "detectedIntent": "field_collection",
    "currentFieldName": "customerName",
    "failureReason": null
  }
}
```

### Example 2: Collect Name
```
Request: "John Doe"
Expected Response:
{
  "debug": {
    "collectedFields": {"customerName": "John Doe"},
    "currentFieldName": "customerEmail",
    "failureReason": null
  }
}
```

### Example 3: Random Input (Should Fail)
```
Request: "xyz123"
Expected Response:
{
  "debug": {
    "detectedIntent": null,
    "failureReason": "All conditions failed",
    "pathsEvaluated": ["appointmentPath (failed)"]
  }
}
```

---

## ?? Frontend Integration

### React Example
```typescript
const response = await executeAgent(datasetId, prompt);

if (response.debug) {
  setDebugInfo({
    sessionId: response.chatSessionId,
    intent: response.debug.detectedIntent,
    collected: response.debug.collectedFields,
    nextField: response.debug.currentFieldName,
    error: response.debug.failureReason
  });
}
```

### Angular Example
```typescript
this.agentService.executeAgent(datasetId, prompt).subscribe(response => {
  this.debug = {
    sessionId: response.chatSessionId,
    intent: response.debug.detectedIntent,
    collected: response.debug.collectedFields,
    nextField: response.debug.currentFieldName,
    error: response.debug.failureReason
  };
});
```

---

## ?? API Endpoint for Full Session Debug

### Get Complete Session Info
```bash
GET /api/chat/session/{sessionId}/debug
```

**Replace** `{sessionId}` with your session GUID

**Returns:**
```json
{
  "sessionId": "550e8400-e29b-41d4-a716-446655440000",
  "createdAt": "2024-06-22T21:15:30Z",
  "durationSeconds": 120,
  "state": "field_collecting",
  "customer": {
    "name": "John Smith",
    "email": "john@example.com",
    "phone": null
  },
  "collectedFields": {
    "customerName": "John Smith",
    "customerEmail": "john@example.com"
  },
  "messages": [
    {
      "timestamp": "...",
      "sender": "bot",
      "text": "What is your name?"
    },
    {
      "timestamp": "...",
      "sender": "user",
      "text": "John Smith"
    }
  ]
}
```

---

## ?? Decision Tree

```
Got a response?
?
?? success == true
?  ?? Great! Check what was collected
?     ?? Is collectedFields populated?
?        ?? YES ? Collection working ?
?        ?? NO ? Check action execution
?
?? success == false
   ?? Check debug.failureReason
      ?? Shows exactly what went wrong
```

---

## ?? Debugging Checklist

When "NoDataReturned" appears:

- [ ] Session ID present? (`chatSessionId` not empty)
- [ ] Intent detected? (`detectedIntent` not null)
- [ ] Conditions checked? (`conditionsPassed` or `conditionsFailed` > 0)
- [ ] Failure reason shown? (`failureReason` populated if failed)
- [ ] Execution trace? (`executionFlow` has entries)

If all YES ? Information available to debug!
If any NO ? Check specific field

---

## ?? Quick Fixes

### "detectedIntent is null"
```
? Check your routing conditions
? Verify keywords in condition values
? Confirm user input matches expected patterns
```

### "collectedFields is empty"
```
? Check if action executed (see executionFlow)
? Verify ChatSession is being saved
? Check AppointmentNotes serialization
```

### "currentFieldName is null"
```
? All fields collected (check state)
? Or field collection didn't execute (check action)
? Or configuration missing field list
```

### "failureReason shows error"
```
? It tells you specifically what failed
? Fix the exact issue mentioned
? Re-test the scenario
```

---

## ? You're Ready!

Now you have complete visibility. Start using these commands:

```javascript
// Copy this into browser console right after any response
(() => {
  console.log("???????????????????????????????????????");
  console.log("SESSION ID:", response.chatSessionId);
  console.log("INTENT:", response.debug.detectedIntent);
  console.log("FIELDS:", response.debug.collectedFields);
  console.log("NEXT:", response.debug.currentFieldName);
  console.log("ERROR:", response.debug.failureReason);
  console.log("???????????????????????????????????????");
  console.table(response.debug.executionFlow);
})();
```

**Save this somewhere handy!** ??

---

## ?? Need More?

- Scenarios ? DEBUG_MODE_RESPONSE_EXAMPLES.md
- Visual Guide ? DEBUG_MODE_VISUAL_GUIDE.md
- Full Troubleshooting ? ENHANCED_DEBUG_FOR_NODATARETURNED.md
- Reference ? DEBUG_MODE_CHECKLIST_AND_REFERENCE.md

**Happy Debugging!** ??

