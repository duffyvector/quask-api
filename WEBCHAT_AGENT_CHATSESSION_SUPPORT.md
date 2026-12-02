# WebChat Agent - ChatSession Support

## Overview

The WebChat agent now supports **ChatSession context** in both:
- ? **Declarative Logic** (JSON-based routing)
- ? **Fallback Logic** (hard-coded RAG)

ChatSession data is automatically available for **conditional routing** and **response personalization**.

---

## What is ChatSession Context?

ChatSession contains customer metadata passed through the conversation:

```csharp
// Available in conditions and variables:
{
  "sessionId": Guid,
  "sessionStartTime": DateTime,          // When the conversation started
  "sessionEndTime": DateTime,            // When the conversation ended (if ended)
  "sessionDurationMinutes": int,         // How long the conversation has been going
  "customerName": string,                // Customer's name
  "customerEmail": string,               // Customer's email
  "customerPhone": string,               // Customer's phone
  "postalCode": string,                  // Appointment location (postal code)
  "county": string,                      // Appointment location (county)
  "appointmentStatus": string,           // e.g., "Pending", "Confirmed", "Cancelled"
  "lastActivityTime": DateTime,          // Last message timestamp
  "isReturningCustomer": bool            // True if session has ended before
}
```

---

## How to Use in Declarative Logic

### Example 1: Route Based on Customer Name

If the customer provided their name, greet them personally:

```json
{
  "id": "personalized-greeting",
  "name": "Personalized Greeting",
  "conditions": [{
    "type": "hasProperty",
    "target": "customerName",
    "value": "true"
  }],
  "actions": [{
    "type": "rag",
    "config": {
      "query": "greeting {customerName} welcome",
      "topK": 3
    }
  }]
}
```

### Example 2: Route Based on Returning Customer

Show different paths for new vs returning customers:

```json
{
  "paths": [
    {
      "id": "returning-customer",
      "name": "Returning Customer Path",
      "conditions": [{
        "type": "equals",
        "target": "returningcustomer",
        "value": true
      }],
      "actions": [{
        "type": "rag",
        "config": {
          "query": "welcome back {customerName} previous orders history",
          "topK": 5,
          "similarityThreshold": 0.6
        }
      }]
    },
    {
      "id": "new-customer",
      "name": "New Customer Path",
      "conditions": [{
        "type": "equals",
        "target": "returningcustomer",
        "value": false
      }],
      "actions": [{
        "type": "rag",
        "config": {
          "query": "welcome introduction getting started",
          "topK": 5
        }
      }]
    }
  ]
}
```

### Example 3: Different Response for Long Sessions

If customer has been in conversation for >30 minutes, offer escalation:

```json
{
  "id": "long-session-support",
  "name": "Extended Support Path",
  "conditions": [{
    "type": "greaterThan",
    "target": "sessionduration",
    "value": 30
  }],
  "actions": [{
    "type": "rag",
    "config": {
      "query": "escalation specialist support long conversation help agent",
      "topK": 5,
      "similarityThreshold": 0.7
    }
  }]
}
```

### Example 4: Postal Code-Based Routing

Show location-specific information:

```json
{
  "id": "location-specific",
  "name": "Location Specific Response",
  "conditions": [{
    "type": "hasProperty",
    "target": "postalcode",
    "value": "true"
  }],
  "actions": [{
    "type": "rag",
    "config": {
      "query": "stores locations near {postalCode} {county}",
      "topK": 3,
      "promptTemplate": "The customer is in {postalCode}, {county}. Show nearby locations."
    }
  }]
}
```

### Example 5: Appointment Status Routing

Handle customers with pending appointments differently:

```json
{
  "id": "pending-appointment",
  "name": "Pending Appointment Path",
  "conditions": [{
    "type": "contains",
    "target": "appointmentstatus",
    "value": "pending"
  }],
  "actions": [{
    "type": "rag",
    "config": {
      "query": "appointment confirmation reschedule {customerName}",
      "topK": 5
    }
  }]
}
```

---

## Condition Targets for ChatSession

| Target | Type | Example | Use Case |
|--------|------|---------|----------|
| `sessionstarttime` | DateTime | `"2024-01-15T10:30:00Z"` | Check when conversation started |
| `sessionduration` | int (minutes) | `45` | Route based on conversation length |
| `customername` | string | `"John Smith"` | Personalization |
| `customeremail` | string | `"john@example.com"` | Email-based routing |
| `customerphone` | string | `"555-1234"` | Phone-based routing |
| `postalcode` | string | `"01234"` | Location-specific content |
| `county` | string | `"Hampshire"` | Regional routing |
| `appointmentstatus` | string | `"Confirmed"` | Appointment flow |
| `returningcustomer` | bool | `true` | New vs returning logic |
| `lastactivitytime` | DateTime | `"2024-01-15T10:45:00Z"` | Timing-based routing |

---

## How to Pass ChatSession to the Agent

### From Your Controller/Service:

```csharp
// Your WebChat controller or service
public async Task<WebChatAgentResponseDto> ChatAsync(
    Guid datasetId,
    string userMessage,
    Guid? chatSessionId)
{
    var dataset = await _datasetRepository.GetAsync(datasetId);
    
    // Load the ChatSession
    ChatSession chatSession = null;
    if (chatSessionId.HasValue)
    {
        chatSession = await _chatSessionRepository.GetAsync(chatSessionId.Value);
    }
    
    // Pass it to the executor
    var response = await _webChatExecutorV2.ExecuteAsync(
        dataset,
        userMessage,
        chatSession  // ? Pass here
    );
    
    return response;
}
```

---

## Session Context in Fallback (RAG) Mode

When using the fallback RAG mode (no declarative logic), ChatSession info is **automatically added** to the RAG context:

```
=== CUSTOMER SESSION CONTEXT ===
Customer: John Smith
Email: john@example.com
Phone: 555-1234
Postal Code: 01234
County: Hampshire
Session Duration: 25 minutes
Appointment Status: Pending
=== END SESSION CONTEXT ===

=== RELEVANT KNOWLEDGE BASE CONTEXT ===
[1] Information from knowledge chunks...
=== END CONTEXT ===

USER QUESTION:
Can I reschedule my appointment?
```

The AI sees the customer context and can provide personalized responses.

---

## Complete Example: Window Sales Agent

```json
{
  "version": "1.0",
  "name": "Window Sales Agent with Session Support",
  "description": "Routes conversations based on customer context",
  
  "settings": {
    "maxContextChunks": 5,
    "similarityThreshold": 0.5,
    "temperature": 0.7
  },
  
  "paths": [
    {
      "id": "returning-customer-appointment",
      "name": "Returning Customer with Pending Appointment",
      "conditions": [
        {
          "type": "equals",
          "target": "returningcustomer",
          "value": true
        },
        {
          "type": "contains",
          "target": "appointmentstatus",
          "value": "Pending",
          "operator": "and"
        }
      ],
      "actions": [{
        "type": "rag",
        "config": {
          "query": "appointment confirmation reschedule {customerName} window appointment",
          "topK": 5,
          "promptTemplate": "Welcome back {customerName}! Help them reschedule their window appointment."
        }
      }]
    },
    
    {
      "id": "new-customer-location",
      "name": "New Customer from Specific Location",
      "conditions": [
        {
          "type": "equals",
          "target": "returningcustomer",
          "value": false
        },
        {
          "type": "hasProperty",
          "target": "postalcode",
          "value": "true",
          "operator": "and"
        }
      ],
      "actions": [{
        "type": "rag",
        "config": {
          "query": "welcome window options {postalCode} {county} stores near",
          "topK": 5,
          "similarityThreshold": 0.6
        }
      }]
    },
    
    {
      "id": "long-conversation",
      "name": "Customer in Long Conversation",
      "conditions": [{
        "type": "greaterThan",
        "target": "sessionduration",
        "value": 20
      }],
      "actions": [{
        "type": "rag",
        "config": {
          "query": "scheduling appointment free quote {customerName}",
          "topK": 5,
          "promptTemplate": "{customerName} has been chatting for over 20 minutes. Offer to schedule a consultation."
        }
      }]
    }
  ],
  
  "fallback": {
    "id": "general",
    "actions": [{
      "type": "rag",
      "config": {
        "query": "{userInput}",
        "topK": 5
      }
    }]
  }
}
```

---

## Key Points

? **ChatSession is automatic** - If passed, it's available in conditions
? **Personalization** - Conditions can use customer name, email, location
? **Smart routing** - Different paths for returning vs new customers
? **Session tracking** - Access conversation duration, start time, status
? **Works with both logic modes** - Declarative logic AND fallback RAG
? **No breaking changes** - ChatSession is optional; existing agents still work

---

## Testing Your Logic

### Test Condition 1: Personalization
```json
{
  "type": "equals",
  "target": "customername",
  "value": "John"
}
```
? Will match if customer name is "John"

### Test Condition 2: Location
```json
{
  "type": "contains",
  "target": "postalcode",
  "value": "012"
}
```
? Will match if postal code contains "012"

### Test Condition 3: Session Duration
```json
{
  "type": "greaterThan",
  "target": "sessionduration",
  "value": 15
}
```
? Will match if conversation has lasted >15 minutes

---

## API Reference

### WebChatAgentExecutorV2.ExecuteAsync

```csharp
public async Task<AgentResponseDto> ExecuteAsync(
    Dataset dataset,
    string userPrompt,
    ChatSession chatSession = null  // ? NEW PARAMETER
)
```

**Parameters:**
- `dataset` - The AI dataset configuration
- `userPrompt` - The user's message
- `chatSession` - (Optional) ChatSession with customer context

**Returns:**
- `WebChatAgentResponseDto` with AI response

---

## Troubleshooting

**Q: ChatSession fields are not being recognized in conditions?**
A: Make sure the field names exactly match the targets above (case-insensitive). Use `customername`, not `customer_name`.

**Q: How do I check if a field is empty?**
A: Use `hasProperty` condition type to check if a field exists:
```json
{
  "type": "hasProperty",
  "target": "customeremail",
  "value": "true"
}
```

**Q: Can I use session data in RAG query?**
A: Yes! Use `{customerName}`, `{postalCode}`, etc. in the query or promptTemplate:
```json
"query": "welcome back {customerName} previous order {postalCode}"
```

---

## Summary

ChatSession support enables **context-aware conversational AI**:
- ?? Route based on customer profile
- ?? Location-specific responses
- ?? Time-aware interactions
- ?? Personalized greetings
- ?? Different paths for returning customers

No additional configuration needed - just pass the ChatSession when calling ExecuteAsync!
