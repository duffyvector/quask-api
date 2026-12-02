# Multi-Path Agent Configuration - Quick Reference

## Overview
A JSON-driven system that routes user queries to different conversation paths (Product, Appointment, Service, Default) based on keyword matching, collects required data progressively, and executes follow-up actions (email, calendar, CRM).

---

## Quick Start

### 1. Configuration File Location
```
src\vectorapp.Web.Host\wwwroot\app\samples\agent-configuration-multi-path.json
```

### 2. Basic JSON Structure
```json
{
  "agentType": "WebChat",
  "agentIdentity": "Your agent description",
  "routingRules": {
    "productInquiry": { ... },
    "appointmentScheduling": { ... },
    "serviceInformation": { ... },
    "defaultPath": { ... }
  },
  "dataCollectionStrategy": { ... },
  "responseTemplates": { ... }
}
```

---

## The 4 Paths Explained

### Path 1: Product Inquiry
**When:** User asks about products, pricing, features, warranty
**What Happens:**
1. Retrieves product info from knowledge base
2. No data collection needed
3. Returns product details
4. Offers follow-up questions ("Want a quote?")

**Example Triggers:**
- "What windows do you offer?"
- "How much do they cost?"
- "Tell me about your products"

---

### Path 2: Appointment Scheduling
**When:** User wants to book/schedule an appointment
**What Happens:**
1. Detects appointment request
2. Progressively collects: name ? email ? phone ? date ? time ? type
3. Validates each field before moving to next
4. Creates calendar event
5. Sends confirmation email
6. Syncs to CRM

**Required Fields:**
```
customerName ? customerEmail ? customerPhone ? preferredDate ? preferredTime ? appointmentType
```

**Example Triggers:**
- "I want to schedule an appointment"
- "Can I book a consultation?"
- "When are you available?"

---

### Path 3: Service Information
**When:** User has issue, needs repair/maintenance, has problem
**What Happens:**
1. Collects issue description
2. Asks product type (window/door)
3. Searches knowledge base for solutions
4. Provides troubleshooting steps
5. Offers service appointment if needed

**Required Fields:**
```
issueDescription ? productType (optional)
```

**Example Triggers:**
- "My window is broken"
- "I need help with repairs"
- "This door won't close"
- "Something's wrong with..."

---

### Path 4: Default
**When:** Query doesn't match any path
**What Happens:**
1. Polite decline
2. Redirect to main services
3. Offer help with products, appointments, or service

**Example Triggers:**
- "What's the weather?"
- Any off-topic question

---

## Data Flow

```
User Message
    ?
Intent Detection (Keyword Matching)
    ? (Which path matches?)
    ?? Product ? KB Lookup ? Response
    ?? Appointment ? Collect Data ? Create Event ? Confirm
    ?? Service ? Collect Issue ? KB Lookup ? Help/Escalate
    ?? Default ? Redirect
    ?
Store in ChatSessionAttributes
    ?
Execute Actions (Email, Calendar, CRM)
    ?
Return Response + Follow-ups
```

---

## JSON Configuration Guide

### Routing Rules
```json
"productInquiry": {
  "enabled": true,
  "priority": 2,                    // Lower = higher priority (1 = highest)
  "keywords": ["product", "window", "price"],
  "minKeywordMatches": 1,           // At least 1 keyword must match
  "systemPrompt": "You are...",
  "knowledgebaseFilters": {
    "datasetName": "Product_Information",
    "tags": ["products"]
  }
}
```

### Required Collection Fields
```json
"requiredCollectionFields": [
  {
    "fieldName": "customerName",
    "displayName": "Full Name",
    "prompt": "What is your full name?",
    "dataType": "string",
    "validation": {
      "required": true,
      "minLength": 2,
      "maxLength": 100,
      "pattern": "^[a-zA-Z\\s'-]+$"
    }
  }
]
```

### Data Types Supported
- `string` - Text input
- `email` - Email validation
- `phone` - Phone number validation
- `date` - Date parsing
- `number` - Numeric validation

### Validation Rules
- `required` - Field is mandatory
- `minLength` / `maxLength` - String length constraints
- `pattern` - Regex pattern matching
- `allowedValues` - List of acceptable values
- `minDate` / `maxDate` - Date range constraints

---

## Storage: ChatSessionAttributes

Collected data is stored in the ChatSession's DynamicAttributes:

```csharp
chatSession.DynamicAttributes = new Dictionary<string, object>
{
    ["CollectedFields"] = new {
        customerName = "John Smith",
        customerEmail = "john@example.com",
        customerPhone = "555-1234567",
        preferredDate = "2025-02-15",
        preferredTime = "Morning",
        appointmentType = "Consultation"
    },
    ["RoutingPath"] = "appointmentScheduling",
    ["LastUpdateTime"] = DateTime.UtcNow
}
```

**Access from ChatMessage:**
```csharp
var chatSession = await _chatSessionRepository.GetAsync(message.ChatSessionId);
var collectedData = chatSession.DynamicAttributes["CollectedFields"];
var customerName = collectedData["customerName"];
```

---

## Common Implementation Patterns

### Pattern 1: Get Current Route
```csharp
var route = _intentDetectionService.DetectRoute(userMessage, config);
var routingRule = config.RoutingRules[route];
```

### Pattern 2: Check if Data Collection Needed
```csharp
var isCollectionNeeded = routingRule.RequiredCollectionFields?.Any() ?? false;
if (isCollectionNeeded) {
    var result = await _dataCollectionService.CollectRequiredDataAsync(
        chatSession, routingRule, userInput
    );
}
```

### Pattern 3: Get Collected Data
```csharp
if (chatSession.DynamicAttributes.ContainsKey("CollectedFields")) {
    var fields = chatSession.DynamicAttributes["CollectedFields"] as Dictionary<string, object>;
    var customerName = fields["customerName"];
}
```

### Pattern 4: Build Augmented Prompt
```csharp
var prompt = await _promptAugmentationService.BuildAugmentedPromptAsync(
    userMessage, chatSession, routingRule, knowledgeChunks, config
);
// Result includes: agent identity + conversation + collected data + KB context
```

---

## Actions That Can Execute

### After Appointment Collection
- ? Create calendar event (Outlook)
- ? Send confirmation email
- ? Create CRM lead (Dynamics 365)

### After Service Request
- ? Log service request
- ? Send issue summary email
- ? Create support ticket
- ? Escalate if needed

### After Product Inquiry
- ? Send product sheet
- ? Log sales lead
- ? Queue for sales follow-up

---

## Field Validation Examples

### Email Validation
```json
{
  "fieldName": "email",
  "dataType": "email",
  "validation": {
    "required": true,
    "pattern": "^[^@]+@[^@]+\\.[^@]+$"
  }
}
```

### Phone Validation
```json
{
  "fieldName": "phone",
  "dataType": "phone",
  "validation": {
    "required": true,
    "pattern": "^[\\d\\s\\-()\\+]+$",
    "minLength": 10
  }
}
```

### Dropdown/Choice Validation
```json
{
  "fieldName": "appointmentType",
  "dataType": "string",
  "validation": {
    "required": true,
    "allowedValues": ["Consultation", "Installation", "Follow-up"]
  }
}
```

### Date Validation
```json
{
  "fieldName": "preferredDate",
  "dataType": "date",
  "validation": {
    "required": true,
    "minDate": "today",
    "maxDate": "+90days"
  }
}
```

---

## Debugging Tips

### Enable Logging
```json
"logging": {
  "enabled": true,
  "logRoutingDecisions": true,
  "logDataCollection": true,
  "logApiCalls": true
}
```

### Check Intent Detection
```csharp
var route = _intentDetectionService.DetectRoute(message, config);
// Check: logs show which keywords matched and which route won
```

### Check Data Collection
```csharp
var collectionResult = await _dataCollectionService.CollectRequiredDataAsync(
    chatSession, route, userInput
);
// Check: IsComplete, IsValid, ErrorMessage, NextPrompt
```

### Check Collected Data
```csharp
var collected = chatSession.DynamicAttributes["CollectedFields"];
// Debug: Verify all expected fields are present and valid
```

---

## Common Issues & Solutions

| Issue | Solution |
|-------|----------|
| Wrong path selected | Check keywords in routing rule vs. user message |
| Data not collecting | Check requiredCollectionFields list in route |
| Validation failing | Check pattern regex or validation rules |
| Email not sending | Check emailService configuration |
| Calendar not syncing | Check calendarService and provider settings |
| Data not in session | Verify UpdateChatSessionAttributes is called |

---

## File Locations

| File | Purpose |
|------|---------|
| `agent-configuration-multi-path.json` | JSON config with all 4 paths |
| `MULTI_PATH_AGENT_CONFIGURATION_GUIDE.md` | Full developer guide |
| `MultiPathAgentImplementation.cs` | Service implementations |
| `WebChatAgentExecutorV2.cs` | Main orchestrator |

---

## Next Steps

1. **Load Configuration**
   ```csharp
   var config = JsonConvert.DeserializeObject<AgentConfiguration>(
       dataset.AgentConfiguration
   );
   ```

2. **Detect Intent**
   ```csharp
   var route = _intentDetectionService.DetectRoute(userMessage, config);
   ```

3. **Collect Data** (if needed)
   ```csharp
   var result = await _dataCollectionService.CollectRequiredDataAsync(
       chatSession, config.RoutingRules[route], userInput
   );
   ```

4. **Build Prompt**
   ```csharp
   var prompt = await _promptAugmentationService.BuildAugmentedPromptAsync(
       userMessage, chatSession, selectedRoute, knowledgeChunks, config
   );
   ```

5. **Call AI**
   ```csharp
   var response = await _aiService.GenerateResponseAsync(prompt);
   ```

6. **Handle Response**
   ```csharp
   var result = await _responseHandlingService.HandleAiResponseAsync(
       response, chatSession, selectedRoute, template
   );
   ```

---

## Support

For full documentation, see: `MULTI_PATH_AGENT_CONFIGURATION_GUIDE.md`
