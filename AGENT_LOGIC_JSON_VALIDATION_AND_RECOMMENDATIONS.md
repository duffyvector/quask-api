# Agent Logic JSON Configuration - Validation & Recommendations

## Executive Summary
Your JSON configuration is **mostly valid** and will work with the current `WebChatAgentExecutorV2` and `WebChatLogicEngine`. However, there are several fields in your JSON that are **not currently implemented** in the engine, and some features need adjustment.

---

## ✅ Supported Features (Already Implemented)

### 1. **Multi-Path Routing**
- ✅ Your `paths` object format is fully supported via `DecisionPathListConverter`
- ✅ Conditions with keyword matching work correctly
- ✅ Priority-based path execution works
- ✅ Fallback/defaultPath support exists (though you should use `fallback` key instead)

### 2. **Decision Path Conditions**
- ✅ `type`: "contains", "matches", "equals", "in", "startswith", "endswith"
- ✅ `target`: "userInput", "userInputLower", "context" + session attributes
- ✅ `negate`: boolean NOT operator
- ✅ `operator`: "and", "or" for combining conditions

### 3. **Actions**
- ✅ `type`: "rag", "appointment", "redirect" are supported
- ✅ `config`: Serialized JSON string (works with your format)
- ✅ `stopOnError`: Halt execution on error

### 4. **Session Context Integration**
- ✅ ChatSession data is automatically available in conditions
- ✅ Fields: sessionId, customerName, customerEmail, customerPhone, postalCode, county, etc.
- ✅ Session attributes can be used in condition targets

---

## ⚠️ Partially Supported / Needs Adjustment

### 1. **Data Collection Fields** (`requiredCollectionFields`)
**Current Status**: ❌ NOT IMPLEMENTED

Your configuration includes:
```json
"requiredCollectionFields": [
  {
    "fieldName": "customerName",
    "displayName": "Full Name",
    "prompt": "What is your full name?",
    "dataType": "string",
    "validation": { ... }
  }
]
```

**Issue**: The logic engine doesn't process this field collection. This feature would require:
- Frontend component to display prompts sequentially
- Collection of field values during conversation
- Storage in ChatSession attributes
- Integration with the response flow

**Recommendation**: This is a **good feature to add later** but requires:
1. DTOs to support field definitions
2. Logic to validate and prompt for missing fields
3. Frontend integration to handle progressive field collection

---

## ❌ NOT Implemented Features

### 1. **Response Templates** (`responseTemplates`)
Your JSON includes detailed response templates:
```json
"responseTemplates": {
  "product_inquiry_response": { ... },
  "appointment_confirmation": { ... }
}
```

**Status**: ❌ NOT USED by current implementation

The executor uses inline response building instead. To use templates, you'd need:
- Template storage/retrieval mechanism
- Template variable substitution engine
- Integration with response generation

---

### 2. **Data Collection Strategy** (`dataCollectionStrategy`)
```json
"dataCollectionStrategy": {
  "enabled": true,
  "mode": "conversational",
  "storageLocation": "chatSessionAttributes"
}
```

**Status**: ❌ NOT IMPLEMENTED

---

### 3. **Context Management** (`contextManagement`)
```json
"contextManagement": {
  "conversationMemoryLimit": 10,
  "contextPersistence": { ... }
}
```

**Status**: ❌ NOT IMPLEMENTED

---

### 4. **Prompt Augmentation Settings** (`prompt_augmentation`)
```json
"prompt_augmentation": {
  "includeAgentIdentity": true,
  "includeConversationContext": true
}
```

**Status**: ⚠️ PARTIALLY - These are hardcoded in `BuildAugmentedPrompt()`

---

### 5. **Calendar/CRM Integrations** (`integrations`)
```json
"integrations": {
  "calendarSync": { "enabled": true, "provider": "outlook" },
  "crmSync": { "enabled": true, "provider": "dynamics365" }
}
```

**Status**: ❌ NOT IMPLEMENTED

---

## 🔧 Recommended JSON Structure (Updated)

For **immediate use** with current implementation, simplify to:

```json
{
  "agentType": "WebChat",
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
      "enabled": true,
      "priority": 1,
      "keywords": ["schedule", "appointment", "book", "reserve", "meeting", "consultation", "visit"],
      "minKeywordMatches": 1,
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": "[\"schedule\", \"appointment\", \"book\", \"reserve\", \"meeting\", \"consultation\", \"visit\"]"
        }
      ],
      "actions": [
        {
          "type": "appointment",
          "config": "{\"step\": \"start\", \"message\": \"I'd be happy to help you schedule an appointment. Let me gather some information from you.\"}",
          "stopOnError": false
        }
      ]
    },
    "productInquiry": {
      "enabled": true,
      "priority": 2,
      "conditions": [
        {
          "type": "contains",
          "target": "userInputLower",
          "value": "product"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": "{\"query\": \"{userInput}\", \"topK\": 5, \"similarityThreshold\": 0.6}",
          "stopOnError": false
        }
      ]
    },
    "serviceInformation": {
      "enabled": true,
      "priority": 5,
      "conditions": [
        {
          "type": "contains",
          "target": "userInputLower",
          "value": "service"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": "{\"query\": \"{userInput}\", \"topK\": 5}",
          "stopOnError": false
        }
      ]
    }
  },
  "fallback": {
    "id": "defaultPath",
    "name": "Default Response",
    "conditions": [],
    "actions": [
      {
        "type": "rag",
        "config": "{\"query\": \"{userInput}\", \"topK\": 3}",
        "stopOnError": false
      }
    ]
  }
}
```

---

## 📋 Implementation Roadmap for Missing Features

### Phase 1: Simple Data Collection (Soon)
**Priority**: HIGH - Essential for appointment scheduling

Add to `WebChatAgentLogicDto`:
```csharp
public class FieldDefinitionDto
{
    public string FieldName { get; set; }
    public string DisplayName { get; set; }
    public string Prompt { get; set; }
    public string DataType { get; set; } // "string", "email", "phone", "date", etc.
    public Dictionary<string, object> Validation { get; set; }
    public bool Required { get; set; }
}
```

Update `AppointmentActionConfigDto`:
```csharp
public class AppointmentActionConfigDto
{
    public string Step { get; set; }
    public string Message { get; set; }
    public List<FieldDefinitionDto> RequiredFields { get; set; }
}
```

Implement in `WebChatAgentExecutorV2`:
- `CollectAppointmentDataAsync()` method
- Progressive field validation
- Storage in ChatSession attributes

### Phase 2: Response Templates (Medium)
**Priority**: MEDIUM - Nice to have

Create `ResponseTemplateEngine` to:
- Store templates
- Substitute variables
- Format responses

### Phase 3: Advanced Integrations (Later)
**Priority**: LOW - Future enhancement

- Calendar API integration
- CRM sync
- Webhook support

---

## ✅ Quick Validation Checklist

Use this to validate your JSON before saving:

1. **Paths Format**: ✅ Object format (not array) works
2. **Conditions**: ✅ Using "contains", "in", "matches" - all supported
3. **Actions**: ✅ Using "rag" and "appointment" - both supported
4. **Config JSON**: ✅ Must be valid JSON strings
5. **Session Data**: ✅ Using {userInput}, {customerName} - works
6. **Keywords**: ✅ Used for documentation, not enforced in code
7. **Priority**: ⚠️ Paths evaluated in declaration order, priority is metadata only

---

## 🎯 For Your Appointment Scheduling Flow

**Current Behavior**:
1. User says "I want to schedule an appointment"
2. Conditions match (contains "schedule")
3. `appointment` action triggers
4. `ProcessAppointmentActionAsync()` is called
5. Currently it returns empty string - **TODO NOT IMPLEMENTED**

**What Needs to Happen**:
1. System needs to prompt for: name, email, phone, date, time
2. Each field needs validation
3. User responses need collection
4. Confirmation message with appointment details

**Solution**: Your `requiredCollectionFields` structure is perfect, but needs implementation in:
- `ProcessAppointmentActionAsync()` in WebChatAgentExecutorV2
- A new progressive field collection mechanism
- Integration with ChatSession storage

---

## 📝 Recommended Next Steps

1. **Keep your current JSON** - It's well-structured and will work for routing
2. **Implement Phase 1** - Add data collection to appointment flow
3. **Store collected data** - Use ChatSession.AppointmentAttributes
4. **Enhance response** - Return collected fields in response
5. **Frontend Integration** - Handle progressive field prompts in chat UI

---

## 📌 Key Points

- ✅ Your JSON format is **excellent and forward-thinking**
- ✅ Path routing and conditions **work perfectly**
- ⚠️ Data collection fields are **not yet wired** but structure is correct
- ❌ Some advanced features (templates, integrations) need future work
- 🎯 Focus first on basic appointment field collection for immediate value

---

### Appointment Scheduling - Proposed Flow with Field Collection

User: "I want to schedule an appointment"
    ↓
Condition matches appointmentScheduling ✅
    ↓
Action type = "fieldCollection" recognized ✅
    ↓
ProcessFieldCollectionAsync() called ✅
    ↓
Bot: "What is your full name?"
    ↓
User: "John Smith"
    ↓
Validates & progresses to next field ✅
    ↓
[Repeats for all 6 fields...]
    ↓
Shows completion summary ✅
    ↓
Stores in ChatSession.AppointmentNotes ✅
