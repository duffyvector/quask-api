# ChatSession Support - Quick Reference

## TL;DR

ChatSession context is now available in WebChat agent logic!

```csharp
// Pass ChatSession to the executor
var response = await _webChatExecutorV2.ExecuteAsync(
    dataset,
    userMessage,
    chatSession  // ? NEW: Pass it here
);
```

---

## Available Session Fields

| Field | Type | Example |
|-------|------|---------|
| `sessionId` | Guid | `d11d72b1-249a-43e2-9ebf-665308aa5876` |
| `sessionStartTime` | DateTime | `2024-01-15T10:30:00Z` |
| `sessionEndTime` | DateTime | `2024-01-15T11:00:00Z` |
| `sessionDurationMinutes` | int | `30` |
| `customerName` | string | `"John Smith"` |
| `customerEmail` | string | `"john@example.com"` |
| `customerPhone` | string | `"555-1234"` |
| `postalCode` | string | `"01234"` |
| `county` | string | `"Hampshire"` |
| `appointmentStatus` | string | `"Pending"` |
| `lastActivityTime` | DateTime | `2024-01-15T10:45:00Z` |
| `isReturningCustomer` | bool | `true` |

---

## Use in Conditions

### Check if Name Provided
```json
{
  "type": "hasProperty",
  "target": "customerName",
  "value": "true"
}
```

### Check if Returning Customer
```json
{
  "type": "equals",
  "target": "returningcustomer",
  "value": true
}
```

### Check Session Duration
```json
{
  "type": "greaterThan",
  "target": "sessionduration",
  "value": 30
}
```

### Check Location
```json
{
  "type": "hasProperty",
  "target": "postalcode",
  "value": "true"
}
```

---

## Use in RAG Queries

```json
{
  "type": "rag",
  "config": {
    "query": "welcome back {customerName} nearby locations {postalCode}",
    "promptTemplate": "Greet {customerName} who is in {postalCode}, {county}"
  }
}
```

---

## Quick Examples

### Personalized Greeting
```json
{
  "id": "greeting",
  "conditions": [{"type": "hasProperty", "target": "customername", "value": "true"}],
  "actions": [{
    "type": "rag",
    "config": {
      "query": "greeting welcome {customerName}",
      "topK": 3
    }
  }]
}
```

### Location-Specific Help
```json
{
  "id": "location-help",
  "conditions": [{"type": "hasProperty", "target": "postalcode", "value": "true"}],
  "actions": [{
    "type": "rag",
    "config": {
      "query": "stores near {postalCode} {county}",
      "topK": 5
    }
  }]
}
```

### Returning Customer Special
```json
{
  "id": "returning",
  "conditions": [{"type": "equals", "target": "returningcustomer", "value": true}],
  "actions": [{
    "type": "rag",
    "config": {
      "query": "welcome back {customerName} return customer loyalty",
      "topK": 5
    }
  }]
}
```

### Long Conversation Escalation
```json
{
  "id": "escalate",
  "conditions": [{"type": "greaterThan", "target": "sessionduration", "value": 45}],
  "actions": [{
    "type": "rag",
    "config": {
      "query": "specialist support escalation {customerName}",
      "topK": 5
    }
  }]
}
```

---

## Implementation Checklist

- [ ] Update your controller/service to load ChatSession
- [ ] Pass ChatSession to `ExecuteAsync()`
- [ ] Update DeclarativeLogic JSON with session-based conditions
- [ ] Test with returning customers
- [ ] Test with location-based routing
- [ ] Test with long conversations

---

## Code Example

```csharp
// In your WebChat controller or service
public async Task<WebChatAgentResponseDto> PostMessage(
    Guid datasetId,
    string message,
    Guid? chatSessionId)
{
    // Load dataset
    var dataset = await _datasetRepository.GetAsync(datasetId);
    
    // Load ChatSession
    ChatSession chatSession = null;
    if (chatSessionId.HasValue)
    {
        chatSession = await _chatSessionRepository.GetAsync(chatSessionId.Value);
    }
    
    // Execute with session context
    var response = await _webChatExecutorV2.ExecuteAsync(
        dataset,
        message,
        chatSession  // ? Pass it here
    );
    
    return response;
}
```

---

## What Changed?

| Aspect | Before | After |
|--------|--------|-------|
| Method Signature | `ExecuteAsync(Dataset, string)` | `ExecuteAsync(Dataset, string, ChatSession)` |
| Session Context | ? Not available | ? Available in conditions |
| Personalization | ? Generic responses | ? Personalized by customer |
| Routing | ? Input-only based | ? Input + context based |

---

## Files Modified

1. **WebChatAgentLogicDto.cs** - Added `ChatSessionContextDto` class
2. **WebChatLogicEngine.cs** - Updated condition targets
3. **WebChatAgentExecutorV2.cs** - Added `ExecuteAsync(Dataset, string, ChatSession)` overload

---

## Backward Compatibility

? **Fully backward compatible** - ChatSession parameter is optional
? **Existing agents still work** - Old code continues to work unchanged
? **No breaking changes** - Just add ChatSession when you have it

```csharp
// Old code still works
await _webChatExecutorV2.ExecuteAsync(dataset, userMessage);

// New code with session
await _webChatExecutorV2.ExecuteAsync(dataset, userMessage, chatSession);
```

---

## Condition Targets Reference

```
userinput              // The user's message (original)
userinputlower         // The user's message (lowercase)
context                // Full context dictionary
time                   // Current UTC time
userdata               // Custom user data
sessionstarttime       // When conversation started
sessionduration        // How long conversation has been (minutes)
customername           // Customer's name
customeremail          // Customer's email
customerphone          // Customer's phone
postalcode             // Customer's postal code
county                 // Customer's county
appointmentstatus      // Appointment status
returningcustomer      // Is returning customer (bool)
lastactivitytime       // Last message time
```

---

## Next Steps

1. ? Review the complete documentation: `WEBCHAT_AGENT_CHATSESSION_SUPPORT.md`
2. ? Update your controller to pass ChatSession
3. ? Add session-based conditions to your logic
4. ? Test with real customer data
5. ? Monitor effectiveness in fallback mode

Need help? Check the examples in the full documentation!
