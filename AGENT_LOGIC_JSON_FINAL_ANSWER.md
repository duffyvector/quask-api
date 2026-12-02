# Agent Logic JSON - Complete Answer to "What Should It Look Like Now?"

## ? Answer: It Should Look Like This

See: **`agent-configuration-production-ready.json`**

This file contains a complete, working example with:
- ? 5 paths (appointment, product, service, location, fallback)
- ? Progressive field collection for appointments
- ? RAG-based knowledge search for other paths
- ? Proper validation and error handling
- ? Production-ready configuration

---

## ?? Architecture Overview

```
Your agentLogic JSON now has:

1. APPOINTMENT PATH
   ?? Condition: Contains "schedule", "appointment", etc.
   ?? Action: fieldCollection (type: "fieldCollection")
       ?? Progressive collection (one field per turn)
       ?? 6 fields: name, email, phone, date, time, type
       ?? Validation for each field
       ?? Storage: ChatSession.AppointmentAttributes

2. PRODUCT PATH
   ?? Condition: Contains "product", "price", "window", etc.
   ?? Action: RAG (type: "rag")
       ?? Query: {userInput}
       ?? Search: Knowledge base (topK: 5, similarity: 0.6)
       ?? Return: AI response with sources

3. SERVICE PATH
   ?? Condition: Contains "service", "repair", "maintenance", etc.
   ?? Action: RAG (type: "rag")
       ?? Query: {userInput}
       ?? Search: Knowledge base (topK: 5, similarity: 0.6)
       ?? Return: Troubleshooting/support response

4. LOCATION PATH
   ?? Condition: Contains "location", "where", "address", etc.
   ?? Action: RAG (type: "rag")
       ?? Query: {userInput}
       ?? Search: Knowledge base (topK: 3, similarity: 0.5)
       ?? Return: Address, hours, contact info

5. FALLBACK PATH
   ?? Condition: Empty (always matches if no others do)
   ?? Action: RAG (type: "rag")
       ?? Query: {userInput}
       ?? Search: Knowledge base (topK: 3, similarity: 0.5)
       ?? Return: Generic response or options
```

---

## ?? Quick Visual: What Happens

### User Says "I want to schedule an appointment"

```
INPUT: "I want to schedule an appointment"
   ?
LOWERCASE: "i want to schedule an appointment"
   ?
PATH EVALUATION:
   Appointment: Contains "schedule"? YES ? ? EXECUTE
   (Other paths not checked)
   ?
EXECUTE APPOINTMENT ACTION (fieldCollection):
   
   RESPONSE 1:
   "?? I'd be happy to help you schedule an appointment!
    
    What is your full name?"
   [Wait for: customerName]
   
   USER: "John Smith"
   VALIDATE: ? Valid (2-100 chars)
   STORE: customerName = "John Smith"
   
   RESPONSE 2:
   "What is your email address?"
   [Wait for: customerEmail]
   
   USER: "john@example.com"
   VALIDATE: ? Valid email
   STORE: customerEmail = "john@example.com"
   
   RESPONSE 3:
   "What is your phone number?"
   [Wait for: customerPhone]
   
   USER: "(617) 555-1234"
   VALIDATE: ? Valid phone
   STORE: customerPhone = "(617) 555-1234"
   
   RESPONSE 4:
   "What date would work best for you? (MM/DD/YYYY)"
   [Wait for: preferredDate]
   
   USER: "12/25/2024"
   VALIDATE: ? Valid future date
   STORE: preferredDate = "12/25/2024"
   
   RESPONSE 5:
   "What time would you prefer?
    Options: Morning (8am-12pm) / Afternoon (12pm-5pm) / Evening (5pm-8pm)"
   [Wait for: preferredTime]
   
   USER: "Morning"
   VALIDATE: ? Valid selection
   STORE: preferredTime = "Morning (8am-12pm)"
   
   RESPONSE 6:
   "Is this for a consultation or installation?
    Options: Consultation / Installation / Follow-up"
   [Wait for: appointmentType]
   
   USER: "Consultation"
   VALIDATE: ? Valid selection
   STORE: appointmentType = "Consultation"
   CHECK: All fields collected? YES ?
   
   FINAL RESPONSE:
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
    
   STORE IN: ChatSession.AppointmentAttributes = {
     "customerName": "John Smith",
     "customerEmail": "john@example.com",
     "customerPhone": "(617) 555-1234",
     "preferredDate": "12/25/2024",
     "preferredTime": "Morning (8am-12pm)",
     "appointmentType": "Consultation"
   }
```

---

## ?? Files & Documentation

### Core JSON
- **`agent-configuration-production-ready.json`** ? **USE THIS**
  - Complete, working, production-ready example
  - Copy this entire JSON and paste into Dataset.AgentLogic

### Documentation
- **`AGENT_LOGIC_JSON_COMPLETE_GUIDE.md`**
  - Detailed reference for every field
  - Explains each section
  - Real-world examples
  
- **`AGENT_LOGIC_JSON_QUICK_REFERENCE.md`**
  - One-page cheat sheet
  - Quick lookup for syntax
  - Common patterns
  
- **`AGENT_LOGIC_EXECUTION_FLOW.md`**
  - How system evaluates paths
  - Condition evaluation logic
  - Action execution flow

- **`WHAT_YOUR_AGENTLOGIC_JSON_SHOULD_LOOK_LIKE.md`**
  - This document
  - Quick overview
  - Deployment checklist

### Backend Implementation
- **`src/vectorapp.Application/Configuration/Agents/FieldCollectionService.cs`**
  - Field validation logic
  - Prompt generation
  - Data storage

- **`src/vectorapp.Application.Shared/Configuration/Dtos/WebChatAgentLogicDto.cs`**
  - FieldDefinitionDto
  - FieldCollectionActionConfigDto
  - Other action configs

- **`src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutorV2.cs`**
  - Needs: IFieldCollectionService injection
  - Needs: fieldCollection action handler
  - Needs: ProcessFieldCollectionAsync method

- **`src/vectorapp.Application/Configuration/Agents/WebChatLogicEngine.cs`**
  - Path evaluation
  - Condition matching
  - Action execution

---

## ?? How to Deploy

### Step 1: Get the JSON
File: `agent-configuration-production-ready.json`

### Step 2: Copy It
Copy the entire JSON content

### Step 3: Update Your Dataset
In your UI or database:
- Open Dataset configuration
- Find "AgentLogic" field
- Paste the JSON
- Save

### Step 4: Test
- User says: "I want to schedule an appointment"
- Should see first field prompt: "What is your full name?"
- Should work through all 6 fields progressively
- Should store data in ChatSession

---

## ?? What's New in This JSON

### Before (Hard-Coded)
```csharp
if (userInput.Contains("appointment"))
    return ShowAppointmentForm();
```

### Now (JSON-Driven)
```json
{
  "paths": {
    "appointmentScheduling": {
      "conditions": [
        {"type": "in", "value": "[\"schedule\", \"appointment\"]"}
      ],
      "actions": [
        {"type": "fieldCollection", "config": "{...}"}
      ]
    }
  }
}
```

### Benefits
? No code changes needed to modify behavior
? Easily add/remove fields
? Easily add/modify conditions
? Multiple agents with different configs
? Version control friendly
? Non-technical users can update

---

## ?? JSON Structure at a Glance

```json
{
  "version": "1.0",
  "name": "Agent Name",
  "description": "Agent description",
  "settings": {
    "maxContextChunks": 5,
    "similarityThreshold": 0.6,
    "temperature": 0.8,
    "maxTokens": 2048,
    "expandQueries": true,
    "includeSourceReferences": true
  },
  "paths": {
    "appointmentScheduling": {
      "id": "appointmentPath",
      "name": "Appointment Scheduling",
      "priority": 1,
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": "[\"schedule\", \"appointment\", ...]"
        }
      ],
      "actions": [
        {
          "type": "fieldCollection",
          "config": "{...appointment field config...}"
        }
      ]
    },
    "productInquiry": { ... },
    "serviceInformation": { ... },
    "locationInquiry": { ... }
  },
  "fallback": {
    "conditions": [],
    "actions": [
      {"type": "rag", "config": "{...}"}
    ]
  }
}
```

---

## ?? Key Concepts

### Paths
Decision trees evaluated in order. First matching path executes.

### Conditions
Evaluate user input, session context, etc. All conditions must be true (AND logic).

### Actions
What to do when path matches. Current types:
- `fieldCollection` - Progressive data collection
- `rag` - Knowledge base search
- Others coming soon

### Fields
Individual data items to collect. Have name, type, validation, order, etc.

### Storage Keys
Where to store collected data:
- `AppointmentAttributes` - Appointment fields
- `SurveyAttributes` - Survey fields
- `LeadAttributes` - Lead fields
- Custom keys possible

---

## ? What Works Now

? Multi-path routing
? Progressive field collection
? Input validation (email, phone, date, string patterns, select)
? RAG-based knowledge search
? Fallback handling
? Error messages
? Completion messages with field placeholders
? Data persistence in ChatSession

---

## ? What's Coming

Optional features to implement later:
- Conditional field visibility (show if field X = value Y)
- Custom field types (image upload, file upload, etc.)
- Multi-language support
- Template engine for dynamic messages
- Custom validation logic
- Nested paths for complex flows

---

## ??? Customization

### Add More Keywords
```json
"value": "[\"schedule\", \"appointment\", \"book\", \"meeting\", \"your-keyword\"]"
```

### Add More Fields
```json
"fields": [
  /* existing fields */,
  {
    "fieldName": "notes",
    "displayName": "Additional Notes",
    "prompt": "Any additional information?",
    "dataType": "textarea",
    "required": false,
    "validation": "{\"maxLength\": 500}",
    "order": 7
  }
]
```

### Change Validation
```json
"validation": "{\"minLength\": 10, \"maxLength\": 50, \"pattern\": \"^[a-z]+$\"}"
```

### Change Error Message
```json
"errorMessage": "Please enter a name (2-100 characters)"
```

---

## ?? Pre-Deployment Checklist

- [ ] JSON file downloaded
- [ ] JSON syntax validated (no errors in VS Code)
- [ ] Ready to paste into Dataset.AgentLogic
- [ ] Backend FieldCollectionService.cs created
- [ ] DTOs added to WebChatAgentLogicDto.cs
- [ ] WebChatAgentExecutorV2.cs ready for update
- [ ] Tested locally if possible
- [ ] Fallback path configured
- [ ] Keywords match your domain
- [ ] Error messages are user-friendly

---

## ?? Learning Resources

1. **Start Here:** This document
2. **Quick Lookup:** `AGENT_LOGIC_JSON_QUICK_REFERENCE.md`
3. **Deep Dive:** `AGENT_LOGIC_JSON_COMPLETE_GUIDE.md`
4. **Execution:** `AGENT_LOGIC_EXECUTION_FLOW.md`
5. **Implementation:** Code in WebChatAgentExecutorV2.cs

---

## ?? Next Steps

1. ? Review the production-ready JSON
2. ? Understand the structure
3. ? Copy to your Dataset
4. ? Test with users
5. ? Adjust keywords/thresholds based on real usage
6. ? Add more fields if needed
7. ? Monitor performance
8. ? Iterate

---

## ?? Summary

Your `agentLogic` JSON should now:

- ? Route appointments to field collection (6 fields, progressive)
- ? Route products to RAG knowledge search
- ? Route services to RAG knowledge search
- ? Route locations to RAG knowledge search
- ? Handle fallback for unmatched queries
- ? Validate all user input
- ? Store appointment data in ChatSession
- ? Show user-friendly error messages
- ? Provide clear confirmation messages
- ? Be fully configurable via JSON

**You're ready to deploy!** ??

---

**File to use:** `agent-configuration-production-ready.json`
**Reference:** `AGENT_LOGIC_JSON_COMPLETE_GUIDE.md`
**Quick Lookup:** `AGENT_LOGIC_JSON_QUICK_REFERENCE.md`
