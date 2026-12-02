# RAG Prompt Attributes: Abstraction Guide

## Overview

The **PromptAttributesDto** provides an abstract, extensible way for the frontend to pass contextual data to RAG agents without modifying `ChatSession` for each new use case.

## Problem Solved

Previously, `ChatSession` contained hardcoded appointment-specific properties:
- `PreferredAppointmentDateTime`
- `AppointmentNotes`
- `StoreId`
- `PostalCode`, `County`, `State`

This made the entity less abstract and difficult to support multiple use cases. PromptAttributesDto decouples prompt context from session state.

## Architecture

```
???????????????????????????????????????????
?  Frontend/Client Application            ?
???????????????????????????????????????????
             ? SendChatMessageWithAttributesInput
             ?
???????????????????????????????????????????
?  PromptAttributesDto (Flexible Container)?
?                                          ?
?  - StringAttributes                     ?
?  - NumericAttributes                    ?
?  - DateTimeAttributes                   ?
?  - BooleanAttributes (Flags)            ?
?  - ComplexAttributes (JSON)             ?
?  - ArrayAttributes (JSON)               ?
?  - UseCase (Router)                     ?
???????????????????????????????????????????
             ?
             ?
???????????????????????????????????????????
?  PromptAttributesHelper                 ?
?  - ToContextDictionary()                ?
?  - GetStringAttribute()                 ?
?  - GetNumericAttribute()                ?
?  - GetDateTimeAttribute()               ?
?  - GetBooleanAttribute()                ?
?  - GetComplexAttribute()                ?
?  - GetArrayAttribute()                  ?
???????????????????????????????????????????
             ?
             ?
???????????????????????????????????????????
?  WebChatAgentExecutorV2                 ?
?  - ExecuteAsync() [new overload]        ?
?  - ExecuteWithLogicAsync() [enhanced]   ?
?  - BuildPromptAttributesInfo()          ?
???????????????????????????????????????????
             ?
             ?
???????????????????????????????????????????
?  Agent Logic Engine                     ?
?  - Variables in context dict            ?
?  - Conditions can reference attributes  ?
?  - Actions can use attribute data       ?
???????????????????????????????????????????
```

## Usage Examples

### Example 1: Appointment Scheduling (Existing Use Case)

Frontend sends:
```json
{
  "chatSessionId": "550e8400-e29b-41d4-a716-446655440000",
  "datasetId": "550e8400-e29b-41d4-a716-446655440001",
  "userMessage": "I need to schedule an appointment",
  "promptAttributes": {
    "useCase": "appointment",
    "stringAttributes": {
      "location": "New York",
      "serviceType": "consultation"
    },
    "dateTimeAttributes": {
      "preferredDate": "2025-06-15T14:00:00Z",
      "earliestAvailable": "2025-06-10"
    },
    "booleanAttributes": {
      "isUrgent": true,
      "preferVideo": false
    }
  }
}
```

Agent logic can then reference:
```javascript
{
  "conditions": [
    {
      "type": "contains",
      "field": "userPrompt",
      "value": "schedule"
    },
    {
      "type": "equals",
      "field": "attr_str_location",
      "value": "New York"
    },
    {
      "type": "bool",
      "field": "attr_bool_isUrgent"
    }
  ],
  "path": {
    "name": "Urgent NYC Appointment",
    "actions": [
      {
        "type": "appointment",
        "config": {
          "priority": "high",
          "location": "$attr_str_location",
          "preferredDateTime": "$attr_dt_preferredDate"
        }
      }
    ]
  }
}
```

### Example 2: Sales Inquiry (New Use Case)

Frontend sends:
```json
{
  "chatSessionId": "550e8400-e29b-41d4-a716-446655440000",
  "datasetId": "550e8400-e29b-41d4-a716-446655440001",
  "userMessage": "What products do you have under $500?",
  "promptAttributes": {
    "useCase": "sales",
    "stringAttributes": {
      "industry": "manufacturing",
      "companySizeRange": "50-200"
    },
    "numericAttributes": {
      "budget": 500,
      "quantityNeeded": 10
    },
    "arrayAttributes": "[\"quality\", \"sustainability\", \"cost-effective\"]"
  }
}
```

### Example 3: Support Ticket (New Use Case)

Frontend sends:
```json
{
  "chatSessionId": "550e8400-e29b-41d4-a716-446655440000",
  "datasetId": "550e8400-e29b-41d4-a716-446655440001",
  "userMessage": "My account is locked",
  "promptAttributes": {
    "useCase": "support",
    "stringAttributes": {
      "issueCategory": "account",
      "priority": "high"
    },
    "booleanAttributes": {
      "existingCustomer": true,
      "hasActiveContract": true,
      "requiresEscalation": false
    },
    "dateTimeAttributes": {
      "accountCreatedDate": "2020-01-15",
      "lastActiveLogin": "2025-01-08T10:30:00Z"
    }
  }
}
```

## In Application Code

### Helper Utility Usage

```csharp
// In your agent logic or decision handler:
var context = new Dictionary<string, object>();

// Convert attributes to context (done automatically in executor)
var attributeContext = PromptAttributesHelper.ToContextDictionary(promptAttributes);
context.Update(attributeContext);

// Access attributes in your logic:
var location = PromptAttributesHelper.GetStringAttribute(context, "location");
var budget = PromptAttributesHelper.GetNumericAttribute(context, "budget");
var isUrgent = PromptAttributesHelper.GetBooleanAttribute(context, "isUrgent");
var useCase = PromptAttributesHelper.GetUseCase(context);
```

### Executor Usage

```csharp
// Call with new signature:
var response = await _agentExecutor.ExecuteAsync(
    dataset,
    userPrompt: "I need help with X",
    chatSession: currentSession,
    promptAttributes: new PromptAttributesDto
    {
        UseCase = "support",
        StringAttributes = new() { { "category", "billing" } },
        BooleanAttributes = new() { { "isUrgent", true } }
    }
);
```

## Benefits

? **No Schema Changes**: Add new attributes without modifying ChatSession or database  
? **Type-Safe**: Helpers provide typed access to different attribute categories  
? **Extensible**: Support unlimited use cases with flexible attribute structure  
? **Agent-Aware**: Variables appear in agent logic context automatically  
? **Backward Compatible**: Existing code still works, new parameter is optional  
? **Context-Separated**: Request attributes stay separate from session state  
? **Traceable**: RequestId and CreatedAt help track attribute lifecycle  

## Migration Path

1. **Phase 1** (Current): Implement PromptAttributesDto abstraction
2. **Phase 2**: Update API controllers to accept SendChatMessageWithAttributesInput
3. **Phase 3**: Migrate existing appointment logic to use attributes instead of ChatSession properties
4. **Phase 4**: Gradually move other use-case specific properties out of ChatSession

## Best Practices

### DO ?
- Use `StringAttributes` for categorical data and enums
- Use `NumericAttributes` for quantities, budgets, durations
- Use `DateTimeAttributes` for time-based filters
- Use `BooleanAttributes` as flags/toggles
- Use `UseCase` to identify the primary workflow
- Include `RequestId` for audit trails
- Validate attribute data on frontend before sending

### DON'T ?
- Don't put large objects in `ComplexAttributes`
- Don't duplicate data that already exists in ChatSession
- Don't use for storing result data (use response DTOs instead)
- Don't forget to set `UseCase` if your logic branches on it
- Don't send malformed JSON in array/complex attributes

## Performance Considerations

- Attributes are in-memory only, no database persistence
- Context dictionary conversion happens once per request
- Helper methods use simple key lookups (O(1))
- Supports 100+ attributes without noticeable overhead

## Security Notes

- All attribute values are treated as untrusted input
- Sanitize string attributes before using in queries
- Validate numeric and date ranges
- Don't assume boolean attributes came from legitimate source
- Use in decision logic, not directly in SQL/commands
