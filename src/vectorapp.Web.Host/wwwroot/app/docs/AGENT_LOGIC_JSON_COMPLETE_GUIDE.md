# Agent Logic JSON - Complete Reference Guide

## Overview

Your `agentLogic` JSON now should implement a **metadata-driven, multi-path agent** that:
- ? Routes user queries to appropriate handlers (appointment, product, service, location)
- ? Uses **progressive field collection** for appointment scheduling
- ? Uses **RAG (Retrieval-Augmented Generation)** for knowledge-based queries
- ? Falls back to general search if no path matches

---

## JSON Structure (Top Level)

```json
{
  "version": "1.0",
  "name": "Your Agent Name",
  "description": "What this agent does",
  "settings": { /* Global settings */ },
  "paths": { /* Decision paths */ },
  "fallback": { /* Default handler */ }
}
```

---

## Complete Production-Ready JSON

See `agent-configuration-production-ready.json` for the full example.

Key highlights:

### 1. Appointment Path (with Field Collection)
```json
{
  "type": "fieldCollection",
  "config": {
    "collectionMode": "progressive",
    "initialMessage": "?? I'd be happy to help you schedule...",
    "fields": [
      {
        "fieldName": "customerName",
        "displayName": "Full Name",
        "prompt": "What is your full name?",
        "dataType": "string",
        "required": true,
        "validation": {"minLength": 2, "maxLength": 100},
        "order": 1
      },
      {
        "fieldName": "customerEmail",
        "displayName": "Email Address",
        "prompt": "What is your email address?",
        "dataType": "email",
        "required": true,
        "order": 2
      },
      {
        "fieldName": "preferredTime",
        "displayName": "Preferred Time",
        "prompt": "What time would you prefer?",
        "dataType": "select",
        "allowedValues": ["Morning (8am-12pm)", "Afternoon (12pm-5pm)", "Evening (5pm-8pm)"],
        "required": true,
        "order": 5
      }
    ],
    "storageKey": "AppointmentAttributes",
    "completionMessage": "? Perfect! Your appointment request has been received..."
  }
}
```

### 2. Product Inquiry Path (RAG)
```json
{
  "type": "rag",
  "config": {
    "query": "{userInput}",
    "topK": 5,
    "similarityThreshold": 0.6
  }
}
```

### 3. Service Path (RAG)
```json
{
  "type": "rag",
  "config": {
    "query": "{userInput}",
    "topK": 5,
    "similarityThreshold": 0.6
  }
}
```

### 4. Location Path (RAG)
```json
{
  "type": "rag",
  "config": {
    "query": "{userInput}",
    "topK": 3,
    "similarityThreshold": 0.5
  }
}
```

---

## Field Collection Configuration

When `type: "fieldCollection"`, use:

```json
{
  "collectionMode": "progressive|batch|optional",
  "initialMessage": "Opening greeting",
  "fields": [
    {
      "fieldName": "uniqueIdentifier",
      "displayName": "User-Friendly Name",
      "prompt": "Question to ask user?",
      "dataType": "string|email|phone|date|select|number",
      "required": true|false,
      "validation": "JSON validation rules",
      "allowedValues": "JSON array for select fields",
      "placeholder": "Example text",
      "errorMessage": "Custom error message",
      "helpText": "Additional help",
      "order": 1
    }
  ],
  "storageKey": "AppointmentAttributes|SurveyAttributes|etc",
  "completionMessage": "Thank you message with {fieldName} placeholders",
  "maxValidationRetries": 3,
  "allowSkipOptionalFields": false
}
```

### Data Types Supported

| Type | Validation | Example |
|------|-----------|---------|
| `string` | minLength, maxLength, pattern | "John Smith" |
| `email` | Standard email format | "john@example.com" |
| `phone` | 10+ digits with symbols | "(617) 555-1234" |
| `date` | Must be future date | "12/25/2024" |
| `select` | Must be in allowedValues | "Morning (8am-12pm)" |
| `number` | Valid decimal | "42" |
| `textarea` | minLength, maxLength | Multi-line text |

---

## RAG Configuration

When `type: "rag"`, use:

```json
{
  "query": "{userInput}",
  "topK": 5,
  "similarityThreshold": 0.6,
  "resultTransform": "optional transformation",
  "promptTemplate": "optional custom prompt"
}
```

**Variables:**
- `{userInput}` - User's original input
- `{userInputLower}` - Lowercase version
- `{context}` - Session context

---

## Condition Evaluation

Paths are evaluated **in order** by priority. First matching path executes.

### Condition Types

```json
{
  "type": "in|contains|equals|matches|startswith|endswith|greaterThan|lessThan|hasproperty",
  "target": "userInputLower|context|sessionDurationMinutes|customerName|etc",
  "value": "comparison value (as JSON string)",
  "operator": "and|or",
  "negate": false
}
```

### Example Conditions

#### In (keywords)
```json
{
  "type": "in",
  "target": "userInputLower",
  "value": "[\"schedule\", \"appointment\", \"book\"]",
  "operator": "and"
}
```

#### Contains
```json
{
  "type": "contains",
  "target": "userInputLower",
  "value": "appointment",
  "operator": "and"
}
```

#### Equals
```json
{
  "type": "equals",
  "target": "appointmentStatus",
  "value": "pending",
  "operator": "and"
}
```

---

## Path Structure

```json
{
  "id": "uniquePathId",
  "name": "Display Name",
  "description": "What this path does",
  "enabled": true,
  "priority": 1,
  "conditions": [
    {
      "type": "in",
      "target": "userInputLower",
      "value": "[\"keyword1\", \"keyword2\"]",
      "operator": "and"
    }
  ],
  "actions": [
    {
      "type": "fieldCollection|rag|appointment|redirect",
      "config": "{...}",
      "outputVar": "variableName",
      "stopOnError": false
    }
  ]
}
```

---

## Global Settings

```json
{
  "settings": {
    "maxContextChunks": 5,
    "similarityThreshold": 0.6,
    "temperature": 0.8,
    "maxTokens": 2048,
    "expandQueries": true,
    "includeSourceReferences": true
  }
}
```

- `maxContextChunks` - Max knowledge base chunks for RAG (default: 5)
- `similarityThreshold` - Min similarity score 0-1 (default: 0.5)
- `temperature` - AI randomness 0-1 (default: 0.7)
- `maxTokens` - Max response length (default: 2048)
- `expandQueries` - Expand vague queries (default: true)
- `includeSourceReferences` - Include knowledge sources (default: true)

---

## Execution Flow

```
USER INPUT
    ?
EVALUATE CONDITIONS (in order by priority)
    ?? Path 1 conditions match? ? Execute Path 1
    ?? Path 2 conditions match? ? Execute Path 2 (if Path 1 didn't)
    ?? No paths match? ? Execute fallback
    
EXECUTE ACTION
    ?? fieldCollection ? Progressive prompt + validation
    ?? rag ? Search knowledge base
    ?? Other ? Future action types
    
BUILD RESPONSE
    ?? Return message to user
```

---

## Your Appointment Path Breakdown

### What Happens When User Says "I want to schedule"

```
1. USER: "I want to schedule an appointment"

2. CONDITION EVALUATION:
   - Check: "appointment" in "i want to schedule an appointment"?
   - Result: YES ?
   
3. EXECUTE APPOINTMENT ACTION (fieldCollection)
   
   TURN 1:
   - Show: "?? I'd be happy to help you schedule..."
   - Prompt: "What is your full name?"
   - Wait for: customerName
   
   TURN 2 (user says "John Smith"):
   - Validate: ? Valid (2-100 chars)
   - Store: customerName = "John Smith"
   - Prompt: "What is your email address?"
   - Wait for: customerEmail
   
   TURN 3 (user says "john@example.com"):
   - Validate: ? Valid email format
   - Store: customerEmail = "john@example.com"
   - Prompt: "What is your phone number?"
   - Wait for: customerPhone
   
   TURN 4 (user says "(617) 555-1234"):
   - Validate: ? Valid phone format
   - Store: customerPhone = "(617) 555-1234"
   - Prompt: "What date would work best for you?"
   - Wait for: preferredDate
   
   TURN 5 (user says "12/25/2024"):
   - Validate: ? Valid future date
   - Store: preferredDate = "12/25/2024"
   - Prompt: "What time would you prefer?"
   - Options: Morning (8am-12pm) / Afternoon (12pm-5pm) / Evening (5pm-8pm)
   - Wait for: preferredTime
   
   TURN 6 (user says "Morning"):
   - Validate: ? Valid selection
   - Store: preferredTime = "Morning (8am-12pm)"
   - Prompt: "Is this for a consultation or installation?"
   - Options: Consultation / Installation / Follow-up
   - Wait for: appointmentType
   
   TURN 7 (user says "Consultation"):
   - Validate: ? Valid selection
   - Store: appointmentType = "Consultation"
   - Check: All required fields collected? YES ?
   - Send completion message with summary
   - Store in ChatSession.AppointmentAttributes

4. FINAL RESPONSE:
   "? Perfect! Your appointment request has been received.
   
    ?? **Appointment Details:**
    - Name: John Smith
    - Email: john@example.com
    - Phone: (617) 555-1234
    - Date: 12/25/2024
    - Time: Morning (8am-12pm)
    - Type: Consultation
    
    A confirmation has been sent to john@example.com.
    We look forward to seeing you!"
```

---

## Product Inquiry Path Example

```
USER: "How much do your windows cost?"

1. CONDITION EVALUATION:
   - Check: "price" OR "cost" OR "window" in user input?
   - Result: YES ?
   
2. EXECUTE RAG ACTION
   - Query: "How much do your windows cost?"
   - Search knowledge base (topK: 5, similarity: 0.6)
   - Find relevant chunks about pricing
   
3. BUILD RESPONSE
   - Claude generates response from knowledge chunks
   - Include source references (where info came from)
   - Suggest follow-ups
```

---

## Fallback Path

```
USER: "sdkljfsdklfjsdf" (gibberish)

1. NO PATHS MATCH
   - All path conditions evaluated
   - None match
   
2. EXECUTE FALLBACK
   - Query: "sdkljfsdklfjsdf"
   - Search knowledge base
   - Low similarity results ? Generic response
   
3. RESPONSE
   "I'm not sure what you're asking. I can help you with:
   - Product information
   - Appointment scheduling
   - Service & support
   - Store locations"
```

---

## Field Validation Examples

### Email Validation
```json
{
  "fieldName": "email",
  "dataType": "email",
  "errorMessage": "Please enter a valid email (e.g., john@example.com)"
}
```
? john@example.com
? john@example
? invalid.email

### Phone Validation
```json
{
  "fieldName": "phone",
  "dataType": "phone",
  "validation": "{\"minLength\": 10}",
  "errorMessage": "Please enter a 10+ digit phone number"
}
```
? (617) 555-1234
? 617-555-1234
? +1 617 555 1234
? 555-1234 (too short)

### String Validation
```json
{
  "fieldName": "name",
  "dataType": "string",
  "validation": "{\"minLength\": 2, \"maxLength\": 100}",
  "errorMessage": "Name must be 2-100 characters"
}
```
? John Smith
? J (too short)
? [100+ character string] (too long)

---

## Tips for Your JSON

### 1. Keywords Matter
More keywords = better matching
```json
"value": "[\"schedule\", \"appointment\", \"book\", \"reserve\", \"meeting\", \"consultation\", \"when can you\"]"
```

### 2. Priority Order
Paths evaluated top-to-bottom, first match wins:
```json
"priority": 1  // Appointment (most specific)
"priority": 2  // Product
"priority": 3  // Service
"priority": 4  // Location
"priority": 999  // Fallback (lowest)
```

### 3. Similarity Threshold
Lower = more results but less relevant
- Product/Service: 0.6 (broad matches)
- Location: 0.5 (very broad)
- Specific: 0.8 (only exact matches)

### 4. Placeholder Text Helps Users
```json
"placeholder": "(617) 555-1234"
```

### 5. Error Messages Guide Users
```json
"errorMessage": "Please enter a valid phone number (10+ digits)"
```

---

## Migration from Old JSON

**Old way (hard-coded):**
```csharp
if (userInput.Contains("appointment"))
    return ShowAppointmentForm();
```

**New way (JSON-driven):**
```json
{
  "conditions": [{"type": "in", "value": "[\"appointment\"]"}],
  "actions": [{"type": "fieldCollection"}]
}
```

**Benefits:**
- ? No code changes needed
- ? Can change behavior via JSON update
- ? Multiple agents with different configs
- ? Version control friendly

---

## Next Steps

1. **Update your Dataset's AgentLogic** with the production-ready JSON
2. **Test with your UI** - should see progressive prompts
3. **Verify ChatSession storage** - check AppointmentAttributes
4. **Add more keywords** based on actual user queries
5. **Adjust similarity thresholds** if RAG isn't matching well
6. **Add more fields** to appointment if needed

---

## Reference Files

- **Production JSON:** `agent-configuration-production-ready.json`
- **With Field Collection:** `agent-configuration-with-field-collection.json`
- **Execution Flow:** `AGENT_LOGIC_EXECUTION_FLOW.md`
- **Service Implementation:** `FieldCollectionService.cs`
- **Executor Integration:** `WebChatAgentExecutorV2.cs`

---

## Questions?

Each section in this JSON maps to specific code:

| JSON Section | Code File | What It Does |
|---|---|---|
| `conditions` | `WebChatLogicEngine.cs` | Evaluates path matching |
| `fieldCollection` action | `FieldCollectionService.cs` | Progressive data collection |
| `rag` action | `WebChatAgentExecutorV2.cs` | Knowledge base search |
| `storageKey` | `ChatSession.cs` | Stores collected data |

---

**Your agentLogic JSON is now fully configured for:**
- ? Multi-path routing
- ? Progressive appointment field collection
- ? RAG-based knowledge search
- ? Fallback handling
- ? Validation and error messages
- ? Production-ready deployment
