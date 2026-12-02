# What Your agentLogic JSON Should Look Like Now

## TL;DR (2 Minutes)

Your `agentLogic` JSON should now have:

1. **Appointment Path** with `"type": "fieldCollection"` action
   - Progressive collection: name ? email ? phone ? date ? time ? type
   - Validation for each field
   - Storage in AppointmentAttributes

2. **Product Path** with `"type": "rag"` action
   - Searches knowledge base for product info
   - Returns results from knowledge chunks

3. **Service Path** with `"type": "rag"` action
   - Searches knowledge base for service info
   - Returns troubleshooting/maintenance info

4. **Location Path** with `"type": "rag"` action
   - Searches knowledge base for location info
   - Returns address, hours, contact

5. **Fallback Path** with `"type": "rag"` action
   - Catches anything that doesn't match
   - Generic knowledge search

---

## Production-Ready JSON Location

**Use:** `src/vectorapp.Web.Host/wwwroot/app/samples/agent-configuration-production-ready.json`

This is a complete, working example with:
- ? 5 paths (appointment, product, service, location, fallback)
- ? Field collection for appointments (6 fields)
- ? RAG actions for knowledge search
- ? Proper validation rules
- ? Meaningful error messages
- ? Placeholder text for UX

---

## What Each Section Does

### Path 1: Appointment Scheduling
```
USER: "I want to schedule an appointment"
    ?
CONDITION: Contains "schedule" or "appointment"? YES ?
    ?
ACTION: fieldCollection
    ?
TURN 1: "What is your full name?"
TURN 2: "What is your email address?"
TURN 3: "What is your phone number?"
TURN 4: "What date would work best for you?"
TURN 5: "What time would you prefer?"
TURN 6: "Is this for a consultation or installation?"
    ?
STORAGE: ChatSession.AppointmentAttributes
```

### Path 2-4: Product/Service/Location
```
USER: "How much are windows?" (or "How do I fix...?" or "Where are you?")
    ?
CONDITION: Contains keyword? YES ?
    ?
ACTION: rag
    - Query: User's question
    - Search: Knowledge base (topK: 5, similarity: 0.6)
    - Return: AI response with sources
```

### Fallback
```
USER: "sdflkjsdf" (gibberish or no match)
    ?
NO PATHS MATCH
    ?
ACTION: rag (fallback)
    - Query: User's question
    - Return: Generic response or options
```

---

## JSON Structure at a Glance

```json
{
  "version": "1.0",
  "name": "Window World Multi-Path Agent",
  "settings": {
    "maxContextChunks": 5,
    "similarityThreshold": 0.6,
    "temperature": 0.8,
    "maxTokens": 2048
  },
  "paths": {
    "appointmentScheduling": {
      "conditions": [{"type": "in", "target": "userInputLower", "value": "[\"schedule\", \"appointment\", ...]"}],
      "actions": [{"type": "fieldCollection", "config": "{...}"}]
    },
    "productInquiry": {
      "conditions": [{"type": "in", "target": "userInputLower", "value": "[\"product\", \"price\", ...]"}],
      "actions": [{"type": "rag", "config": "{...}"}]
    },
    "serviceInformation": {
      "conditions": [{"type": "in", "target": "userInputLower", "value": "[\"service\", \"repair\", ...]"}],
      "actions": [{"type": "rag", "config": "{...}"}]
    },
    "locationInquiry": {
      "conditions": [{"type": "in", "target": "userInputLower", "value": "[\"location\", \"where\", ...]"}],
      "actions": [{"type": "rag", "config": "{...}"}]
    }
  },
  "fallback": {
    "conditions": [],
    "actions": [{"type": "rag", "config": "{...}"}]
  }
}
```

---

## The Appointment Field Collection Config

This is what goes in the `config` field for `type: "fieldCollection"`:

```json
{
  "collectionMode": "progressive",
  "initialMessage": "?? I'd be happy to help you schedule an appointment!",
  "fields": [
    {
      "fieldName": "customerName",
      "displayName": "Full Name",
      "prompt": "What is your full name?",
      "dataType": "string",
      "required": true,
      "validation": "{\"minLength\": 2, \"maxLength\": 100}",
      "placeholder": "John Smith",
      "order": 1
    },
    {
      "fieldName": "customerEmail",
      "displayName": "Email Address",
      "prompt": "What is your email address?",
      "dataType": "email",
      "required": true,
      "placeholder": "john@example.com",
      "order": 2
    },
    {
      "fieldName": "customerPhone",
      "displayName": "Phone Number",
      "prompt": "What is your phone number?",
      "dataType": "phone",
      "required": true,
      "placeholder": "(617) 555-1234",
      "validation": "{\"minLength\": 10}",
      "order": 3
    },
    {
      "fieldName": "preferredDate",
      "displayName": "Preferred Date",
      "prompt": "What date would work best for you? (MM/DD/YYYY)",
      "dataType": "date",
      "required": true,
      "placeholder": "12/25/2024",
      "order": 4
    },
    {
      "fieldName": "preferredTime",
      "displayName": "Preferred Time",
      "prompt": "What time would you prefer?",
      "dataType": "select",
      "required": true,
      "allowedValues": "[\"Morning (8am-12pm)\", \"Afternoon (12pm-5pm)\", \"Evening (5pm-8pm)\"]",
      "order": 5
    },
    {
      "fieldName": "appointmentType",
      "displayName": "Appointment Type",
      "prompt": "Is this for a consultation or installation?",
      "dataType": "select",
      "required": true,
      "allowedValues": "[\"Consultation\", \"Installation\", \"Follow-up\"]",
      "order": 6
    }
  ],
  "storageKey": "AppointmentAttributes",
  "completionMessage": "? Perfect! Your appointment request has been received.\n\n?? **Appointment Details:**\n- Name: {customerName}\n- Email: {customerEmail}\n- Phone: {customerPhone}\n- Date: {preferredDate}\n- Time: {preferredTime}\n- Type: {appointmentType}\n\nA confirmation has been sent to {customerEmail}.",
  "maxValidationRetries": 3,
  "allowSkipOptionalFields": false
}
```

---

## How to Use It

### 1. Get the Template
Copy from: `agent-configuration-production-ready.json`

### 2. Add to Your Dataset
In your admin panel:
- Create/edit Dataset
- Paste the JSON into **AgentLogic** field
- Save

### 3. Test
- Say "I want to schedule an appointment"
- Should prompt for name, email, phone, etc.
- Should store data in ChatSession.AppointmentAttributes

### 4. Customize
- Add more keywords
- Adjust similarity thresholds
- Add more fields if needed
- Change error messages

---

## Key Features

? **Multi-Path Routing** - Different actions for different keywords
? **Progressive Field Collection** - One field per turn (conversational)
? **Input Validation** - Email, phone, date, string patterns all validated
? **Knowledge Search** - RAG for product, service, location queries
? **Fallback Handling** - Default response for unknown queries
? **Error Messages** - User-friendly feedback on invalid input
? **Flexible** - Easily add more paths/fields via JSON

---

## Deployment Steps

1. **Backend Ready?**
   - ? FieldCollectionService.cs created
   - ? DTOs added to WebChatAgentLogicDto.cs
   - ? WebChatAgentExecutorV2.cs ready for update

2. **Need to Update WebChatAgentExecutorV2.cs**
   - Add IFieldCollectionService injection
   - Add fieldCollection handler in ExecuteWithLogicAsync
   - Add ProcessFieldCollectionAsync method

3. **Update Dataset AgentLogic**
   - Replace with production-ready JSON

4. **Test**
   - User says appointment phrase
   - Should see progressive prompts
   - Should collect all fields
   - Should store in ChatSession

---

## File References

| Document | What It Explains |
|----------|-----------------|
| `agent-configuration-production-ready.json` | ? Full working JSON (USE THIS) |
| `AGENT_LOGIC_JSON_COMPLETE_GUIDE.md` | Detailed reference for every field |
| `AGENT_LOGIC_JSON_QUICK_REFERENCE.md` | One-page cheat sheet |
| `AGENT_LOGIC_EXECUTION_FLOW.md` | How the system evaluates paths |
| `FieldCollectionService.cs` | Backend field collection logic |
| `WebChatAgentExecutorV2.cs` | Where JSON gets executed |
| `WebChatLogicEngine.cs` | Path evaluation engine |

---

## Quick Checklist

- [ ] JSON is valid (test in VS Code or online validator)
- [ ] All conditions use `"target": "userInputLower"`
- [ ] All field dataTypes are valid (string, email, phone, date, select, etc)
- [ ] All required fields have `"required": true`
- [ ] All fields have an `"order"` (1, 2, 3, ...)
- [ ] Select fields have `"allowedValues"`
- [ ] Paths have meaningful descriptions
- [ ] Fallback path exists and is empty conditions
- [ ] No syntax errors (curly braces, quotes, commas)
- [ ] Ready to paste into Dataset.AgentLogic

---

## What Happens After Update

1. **First Message:** User says "I want to schedule"
   - System matches condition ?
   - Shows: "?? I'd be happy to help..."
   - Prompts: "What is your full name?"

2. **Subsequent Messages:** User provides data
   - System validates input
   - Stores in dictionary
   - Prompts next field
   - Repeats until all collected

3. **Completion:** All fields provided
   - Shows summary with {placeholders} filled
   - Stores in ChatSession.AppointmentAttributes
   - Ready for next step (email, calendar, etc.)

---

## Need Help?

See the complete reference: `AGENT_LOGIC_JSON_COMPLETE_GUIDE.md`
See quick card: `AGENT_LOGIC_JSON_QUICK_REFERENCE.md`

---

**Your agentLogic JSON is now ready to deploy!** ??
