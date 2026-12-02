# Debug Mode Response Examples

## Example 1: Successful Field Collection (Name Entered)

```json
{
  "messageText": "What is your email address?",
  "chatSessionId": "550e8400-e29b-41d4-a716-446655440000",
  "success": true,
  "errorMessage": null,
  "debug": {
    "isDebugMode": true,
    "timestamp": "2024-06-22T21:15:30.1234567Z",
    "executionTimeMs": 156,
    "executedPath": "appointmentPath",
    "conditionsEvaluated": [
      {
        "type": "in",
        "target": "userInputLower",
        "value": "john smith",
        "conditionValue": "schedule,appointment,book,appointment booking",
        "result": true,
        "operator": "and"
      }
    ],
    "actionsExecuted": [
      "fieldCollection"
    ],
    "collectedFields": {
      "customerName": "John Smith"
    },
    "currentFieldName": "customerEmail",
    "sessionState": "field_collecting",
    "context": {
      "sessionId": "550e8400-e29b-41d4-a716-446655440000",
      "userInput": "john smith",
      "userInputLower": "john smith",
      "datasetId": "guid-dataset",
      "datasetName": "Appointment Agent",
      "customerName": "John Smith",
      "appointmentStatus": "collecting_fields"
    },
    "warnings": [],
    "processedInput": "john smith",
    "logicSummary": "Intent: field_collection | Paths evaluated: 1 | Conditions: 1P/0F | Executed path: 'appointmentPath' | Actions: 1",
    "detectedIntent": "field_collection",
    "pathsEvaluated": [
      "appointmentPath (passed)"
    ],
    "conditionsPassed": 1,
    "conditionsFailed": 0,
    "executionFlow": [
      "[INTENT] field_collection",
      "[INPUT] john smith",
      "[PATH] appointmentPath (passed)",
      "[CONDITION] in(userInputLower) = true",
      "[ACTION] fieldCollection"
    ],
    "failureReason": null
  }
}
```

### What This Tells You

? Session ID is present: `550e8400-e29b-41d4-a716-446655440000`
? Intent detected: `field_collection`
? Path matched: `appointmentPath`
? Conditions passed: 1, Failed: 0
? Field collected: `customerName: "John Smith"`
? Next field: `customerEmail`
? No errors: `failureReason: null`
? Execution successful: `success: true`

---

## Example 2: NoDataReturned (Routing Failed)

```json
{
  "messageText": "NoDataReturned",
  "chatSessionId": "550e8400-e29b-41d4-a716-446655440001",
  "success": false,
  "errorMessage": "No matching paths found and no fallback defined",
  "debug": {
    "isDebugMode": true,
    "timestamp": "2024-06-22T21:16:00.9876543Z",
    "executionTimeMs": 89,
    "executedPath": null,
    "conditionsEvaluated": [
      {
        "type": "in",
        "target": "userInputLower",
        "value": "hello there",
        "conditionValue": "schedule,appointment,book,appointment booking",
        "result": false,
        "operator": "and"
      },
      {
        "type": "in",
        "target": "userInputLower",
        "value": "hello there",
        "conditionValue": "help,support,issue,problem",
        "result": false,
        "operator": "and"
      }
    ],
    "actionsExecuted": [],
    "collectedFields": {},
    "currentFieldName": null,
    "sessionState": "routing_failed",
    "context": {
      "sessionId": "550e8400-e29b-41d4-a716-446655440001",
      "userInput": "hello there",
      "userInputLower": "hello there",
      "datasetId": "guid-dataset",
      "datasetName": "Appointment Agent"
    },
    "warnings": [
      "No paths available to evaluate"
    ],
    "processedInput": "hello there",
    "logicSummary": "Intent: unknown | Paths evaluated: 2 | Conditions: 0P/2F | Executed path: 'null' | Actions: 0",
    "detectedIntent": null,
    "pathsEvaluated": [
      "appointmentPath (failed - No keyword match)",
      "supportPath (failed - Condition not met)"
    ],
    "conditionsPassed": 0,
    "conditionsFailed": 2,
    "executionFlow": [
      "[INTENT] unknown",
      "[INPUT] hello there",
      "[PATH] appointmentPath (failed)",
      "[CONDITION] in(userInputLower) = false",
      "[PATH] supportPath (failed)",
      "[CONDITION] in(userInputLower) = false",
      "[WARNING] No matching paths found and no fallback defined"
    ],
    "failureReason": "All conditions failed"
  }
}
```

### What This Tells You

? No path matched: `executedPath: null`
? Intent not detected: `detectedIntent: null`
? Conditions failed: 0 passed, 2 failed
? No action executed: `actionsExecuted: []`
? Explicit failure reason: `"All conditions failed"`
?? User input "hello there" didn't match any keywords
?? Should use fallback path or improve conditions

---

## Example 3: NoDataReturned (Name Entered in Initial State)

```json
{
  "messageText": "NoDataReturned",
  "chatSessionId": "550e8400-e29b-41d4-a716-446655440002",
  "success": false,
  "errorMessage": "No matching paths found and no fallback defined",
  "debug": {
    "isDebugMode": true,
    "timestamp": "2024-06-22T21:11:26.5555555Z",
    "executionTimeMs": 245,
    "executedPath": null,
    "conditionsEvaluated": [
      {
        "type": "in",
        "target": "userInputLower",
        "value": "john smith",
        "conditionValue": "schedule,appointment,book",
        "result": false,
        "operator": "and"
      }
    ],
    "actionsExecuted": [],
    "collectedFields": {},
    "currentFieldName": null,
    "sessionState": "routing_failed",
    "context": {
      "sessionId": "550e8400-e29b-41d4-a716-446655440002",
      "userInput": "john smith",
      "userInputLower": "john smith"
    },
    "warnings": [
      "User entered name but didn't use keywords",
      "No field collection path found or conditions mismatched"
    ],
    "processedInput": "john smith",
    "logicSummary": "Intent: unknown | Paths evaluated: 1 | Conditions: 0P/1F | Executed path: 'null' | Actions: 0",
    "detectedIntent": null,
    "pathsEvaluated": [
      "appointmentPath (failed - Expected keywords not found)"
    ],
    "conditionsPassed": 0,
    "conditionsFailed": 1,
    "executionFlow": [
      "[INTENT] unknown",
      "[INPUT] john smith",
      "[PATH] appointmentPath (failed)",
      "[CONDITION] in(userInputLower) = false - looking for schedule/appointment/book keywords",
      "[WARNING] User provided name but not in field collection mode"
    ],
    "failureReason": "Conditions not met - field collection keywords not found"
  }
}
```

### Analysis

This is a **CRITICAL ISSUE** - the user entered their name, but:

? The system is still in `routing_failed` state
? Intent is `null` (not recognizing field collection mode)
? Condition checking for keywords "schedule/appointment/book" 
? User just said "john smith" which doesn't contain those keywords

**Root Cause:** When initially collecting the name, the condition is looking for scheduling keywords, but users won't include those when just answering "What's your name?"

**Solution:** The logic needs to:
1. Have a "field collection" path that doesn't require keywords
2. Track that we're in field collection mode
3. Use different conditions during field collection vs. routing

---

## Example 4: After Email Collected

```json
{
  "messageText": "What is your phone number?",
  "chatSessionId": "550e8400-e29b-41d4-a716-446655440000",
  "success": true,
  "errorMessage": null,
  "debug": {
    "isDebugMode": true,
    "timestamp": "2024-06-22T21:16:30.1234567Z",
    "executionTimeMs": 134,
    "executedPath": "appointmentPath",
    "conditionsEvaluated": [
      {
        "type": "in",
        "target": "userInputLower",
        "value": "john@example.com",
        "conditionValue": "schedule,appointment,book,appointment booking",
        "result": true,
        "operator": "and"  // Note: even email matched as if it contains a keyword
      }
    ],
    "actionsExecuted": [
      "fieldCollection"
    ],
    "collectedFields": {
      "customerName": "John Smith",
      "customerEmail": "john@example.com"
    },
    "currentFieldName": "customerPhone",
    "sessionState": "field_collecting",
    "context": {
      "sessionId": "550e8400-e29b-41d4-a716-446655440000",
      "userInput": "john@example.com",
      "userInputLower": "john@example.com",
      "customerName": "John Smith",
      "customerEmail": "john@example.com",
      "appointmentStatus": "collecting_fields"
    },
    "warnings": [],
    "processedInput": "john@example.com",
    "logicSummary": "Intent: field_collection | Paths evaluated: 1 | Conditions: 1P/0F | Executed path: 'appointmentPath' | Actions: 1",
    "detectedIntent": "field_collection",
    "pathsEvaluated": [
      "appointmentPath (passed)"
    ],
    "conditionsPassed": 1,
    "conditionsFailed": 0,
    "executionFlow": [
      "[INTENT] field_collection",
      "[INPUT] john@example.com",
      "[PATH] appointmentPath (passed - session already in collection mode)",
      "[CONDITION] in(userInputLower) = true",
      "[ACTION] fieldCollection"
    ],
    "failureReason": null
  }
}
```

### What This Shows

? Progress: Now have both `customerName` and `customerEmail`
? Next field: `customerPhone`
? Session state: `"field_collecting"`
? Intent consistent: `"field_collection"`
? Condition still passed: Keeps matching appointment path
? Collecting properly: Each response adds field progress

---

## How to Interpret Debug Output

### For Success (success: true)

```
? Check if collectedFields has new data
? Check currentFieldName for next prompt
? Verify executedPath matches your configuration
? Count of conditionsPassed should be > 0
```

### For Failure (success: false)

```
1. detectedIntent == null?
   ? Agent isn't recognizing the input type
   ? Check your condition keywords

2. pathsEvaluated empty?
   ? No paths in configuration
   ? Check Dataset AgentConfiguration

3. conditionsFailed == total?
   ? All conditions failed
   ? User input doesn't match conditions
   ? May need looser conditions

4. failureReason populated?
   ? It tells you specifically what's wrong
   ? Use this as your debugging hint
```

---

## Real-World Debugging Session

### User says: "Hi, I'd like to schedule an appointment"

**Response:**
```json
{
  "messageText": "What is your full name?",
  "success": true,
  "debug": {
    "detectedIntent": "field_collection",
    "collectedFields": {},
    "currentFieldName": "customerName",
    "pathsEvaluated": ["appointmentPath (passed)"],
    "conditionsPassed": 1,
    "conditionsFailed": 0
  }
}
```

? **Good** - Recognized scheduling intent and is now collecting fields

### User says: "John Smith"

**Response:**
```json
{
  "messageText": "NoDataReturned",
  "success": false,
  "debug": {
    "detectedIntent": null,
    "collectedFields": {},
    "pathsEvaluated": ["appointmentPath (failed)"],
    "failureReason": "Conditions not met - field collection keywords not found"
  }
}
```

? **Problem** - Input doesn't match conditions because "John Smith" doesn't contain keywords

**Fix:** Need to separate routing conditions from field collection conditions

---

## Summary: What Each Response State Means

| success | detectedIntent | collectedFields | Message | Meaning |
|---------|---|---|---|---|
| true | field_collection | empty | "What is your name?" | Starting collection, ask first field |
| true | field_collection | {name} | "What is your email?" | Collecting, ask next field |
| true | field_collection | {name,email} | "What is your phone?" | Collecting, progress continuing |
| false | null | empty | NoDataReturned | Routing failed, no path matched |
| false | null | {data} | NoDataReturned | Session has data but logic failed |
| true | rag_search | any | "Here's the answer..." | Switched to RAG mode |

---

Now you have complete visibility into exactly what's happening! ??

