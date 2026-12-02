# Agent Logic JSON - Quick Reference Card

## ?? Top-Level Structure

```json
{
  "version": "1.0",
  "name": "Agent Name",
  "description": "What it does",
  "settings": { /* global config */ },
  "paths": { /* decision trees */ },
  "fallback": { /* default */ }
}
```

---

## ?? Action Types

### Field Collection (Appointment Scheduling)
```json
{
  "type": "fieldCollection",
  "config": {
    "collectionMode": "progressive",
    "initialMessage": "Opening greeting",
    "fields": [/* field definitions */],
    "storageKey": "AppointmentAttributes",
    "completionMessage": "Thank you! Your {fieldName}..."
  }
}
```

### RAG (Knowledge Base Search)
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

---

## ?? Field Definition

```json
{
  "fieldName": "customerEmail",
  "displayName": "Email Address",
  "prompt": "What is your email?",
  "dataType": "email|string|phone|date|select|number",
  "required": true,
  "validation": "{\"minLength\": 2, \"maxLength\": 100}",
  "allowedValues": "[\"Option 1\", \"Option 2\"]",
  "placeholder": "example@email.com",
  "errorMessage": "Invalid email",
  "helpText": "We'll send confirmation here",
  "order": 1
}
```

---

## ?? Data Types

| Type | Validation | Example | Use For |
|------|---|---|---|
| `string` | minLength, maxLength, pattern | "John Smith" | Names, text |
| `email` | Email format | "john@example.com" | Email addresses |
| `phone` | 10+ digits | "(617) 555-1234" | Phone numbers |
| `date` | Future dates | "12/25/2024" | Appointment dates |
| `select` | Allowed values | "Morning (8am-12pm)" | Choices |
| `number` | Valid decimal | "42" | Quantities, ages |
| `textarea` | minLength, maxLength | Multi-line text | Long text |

---

## ?? Condition Types

```json
{
  "type": "in|contains|equals|matches|startswith|endswith",
  "target": "userInputLower|sessionDurationMinutes|customerName|etc",
  "value": "comparison value",
  "operator": "and|or",
  "negate": false
}
```

### Examples

**In (Keywords)**
```json
{"type": "in", "target": "userInputLower", "value": "[\"appointment\", \"schedule\"]"}
```

**Contains**
```json
{"type": "contains", "target": "userInputLower", "value": "appointment"}
```

**Equals**
```json
{"type": "equals", "target": "appointmentStatus", "value": "pending"}
```

---

## ?? Path Structure

```json
{
  "pathName": {
    "id": "uniqueId",
    "name": "Display Name",
    "priority": 1,
    "conditions": [/* conditions */],
    "actions": [/* actions */]
  }
}
```

---

## ? Common Patterns

### Appointment Scheduling
```json
{
  "conditions": [
    {
      "type": "in",
      "target": "userInputLower",
      "value": "[\"schedule\", \"appointment\", \"book\"]"
    }
  ],
  "actions": [
    {
      "type": "fieldCollection",
      "config": { /* appointment fields */ }
    }
  ]
}
```

### Product Info (RAG)
```json
{
  "conditions": [
    {
      "type": "in",
      "target": "userInputLower",
      "value": "[\"product\", \"price\", \"window\"]"
    }
  ],
  "actions": [
    {
      "type": "rag",
      "config": {
        "query": "{userInput}",
        "topK": 5,
        "similarityThreshold": 0.6
      }
    }
  ]
}
```

### Fallback
```json
{
  "conditions": [],
  "actions": [
    {
      "type": "rag",
      "config": {
        "query": "{userInput}",
        "topK": 3,
        "similarityThreshold": 0.5
      }
    }
  ]
}
```

---

## ?? Execution Flow

```
USER INPUT
    ?
MATCH PATHS (by priority)
    ?? Evaluate conditions
    ?? First match executes
    ?? If none match, use fallback
    ?
EXECUTE ACTION
    ?? fieldCollection ? Progressive prompts
    ?? rag ? Knowledge search
    ?? Other ? Future types
    ?
BUILD RESPONSE
    ?
RETURN TO USER
```

---

## ?? Settings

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

- **maxContextChunks:** Max knowledge chunks (5-10 typical)
- **similarityThreshold:** 0-1, lower = more results
- **temperature:** 0-1, higher = more creative
- **maxTokens:** Response length limit
- **expandQueries:** Expand vague searches
- **includeSourceReferences:** Show knowledge sources

---

## ? Field Collection Flow

```
TURN 1: Show greeting + first field
User: Answers first field
    ?
TURN 2: Validate + show second field
User: Answers second field
    ?
TURN 3: Validate + show third field
... (repeat for each field)
    ?
ALL FIELDS: Show completion message
Store in ChatSession.{storageKey}
```

---

## ??? Validation Rules

### Email
```json
"dataType": "email"
// Auto-validates: user@example.com format
```

### Phone
```json
"dataType": "phone",
"validation": "{\"minLength\": 10}"
// Validates: 10+ digits, symbols allowed
```

### String
```json
"dataType": "string",
"validation": "{\"minLength\": 2, \"maxLength\": 100, \"pattern\": \"^[a-zA-Z\\s]+$\"}"
// Validates: length and regex pattern
```

### Date
```json
"dataType": "date"
// Auto-validates: future dates only
```

### Select
```json
"dataType": "select",
"allowedValues": "[\"Option 1\", \"Option 2\"]"
// Auto-validates: must be in list
```

---

## ?? RAG Configuration

| Setting | Default | Range | Meaning |
|---------|---------|-------|---------|
| `topK` | 5 | 1-10 | Results to retrieve |
| `similarityThreshold` | 0.6 | 0-1 | Min match score |
| `query` | `{userInput}` | Any | Search term |

**Tuning:**
- High topK (10) + Low threshold (0.5) = Broad, lots of results
- Low topK (3) + High threshold (0.8) = Narrow, precise results

---

## ?? Best Practices

1. **Specific Keywords**
   ? `"appointment"`
   ? `"schedule", "appointment", "book", "reserve", "meeting"`

2. **Error Messages**
   ? "Invalid"
   ? "Please enter a valid email address (e.g., john@example.com)"

3. **Placeholder Text**
   ? (no placeholder)
   ? `"placeholder": "(617) 555-1234"`

4. **Field Order**
   ```json
   "order": 1  // Always specify in order of collection
   ```

5. **Similarity Tuning**
   - Generic queries (products): 0.6
   - Broad queries (services): 0.6
   - Specific queries (location): 0.5
   - Exact queries (FAQs): 0.8

---

## ?? Storage Keys

```json
"storageKey": "AppointmentAttributes|SurveyAttributes|LeadAttributes|CustomKey"
```

Data is stored in `ChatSession.{storageKey}` as JSON:
```json
{
  "customerName": "John Smith",
  "customerEmail": "john@example.com",
  "customerPhone": "(617) 555-1234"
}
```

---

## ?? Checklist

- [ ] All conditions use lowercase target (`userInputLower`)
- [ ] All field orders specified (1, 2, 3, ...)
- [ ] All required fields have `"required": true`
- [ ] Email fields use `"dataType": "email"`
- [ ] Phone fields use `"dataType": "phone"`
- [ ] Date fields use `"dataType": "date"`
- [ ] Select fields have `allowedValues`
- [ ] Error messages are user-friendly
- [ ] Placeholder text provided
- [ ] Paths have meaningful descriptions
- [ ] Fallback path always exists
- [ ] Settings match your knowledge base

---

## ?? File Locations

| File | Purpose |
|------|---------|
| `agent-configuration-production-ready.json` | Full production example |
| `AGENT_LOGIC_JSON_COMPLETE_GUIDE.md` | Detailed reference |
| `AGENT_LOGIC_EXECUTION_FLOW.md` | Execution diagrams |
| `FieldCollectionService.cs` | Field collection logic |
| `WebChatAgentExecutorV2.cs` | Agent executor |
| `WebChatLogicEngine.cs` | Path evaluation |

---

## ?? Examples

**See:** `agent-configuration-production-ready.json`

---

**Print this card for quick reference! ???**
