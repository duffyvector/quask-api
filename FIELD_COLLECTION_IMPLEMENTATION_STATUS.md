# Field Collection Implementation - What You Got & What's Next

## ? COMPLETED

### 1. Backend Service Created
**File:** `src/vectorapp.Application/Configuration/Agents/FieldCollectionService.cs`

This service handles:
- ? Getting next uncollected field
- ? Generating prompts dynamically
- ? Validating inputs (email, phone, string patterns, etc.)
- ? Deserializing field definitions from JSON

### 2. DTOs Added
**File:** `src/vectorapp.Application.Shared/Configuration/Dtos/WebChatAgentLogicDto.cs`

Added:
- ? `FieldDefinitionDto` - Represents a single field to collect
- ? `FieldCollectionActionConfigDto` - Configuration for field collection action

### 3. Example JSON Config
**File:** `src/vectorapp.Web.Host/wwwroot/app/samples/agent-configuration-with-field-collection.json`

Shows exactly how to configure:
- ? Field collection action type
- ? Three fields: name, email, phone
- ? Progressive collection mode
- ? Storage in AppointmentAttributes

---

## ? WHAT'S LEFT (ONE INTEGRATION TASK)

### Update WebChatAgentExecutorV2.cs

You need to add fieldCollection handling. Two parts:

#### **Part 1: Inject the service**

```csharp
private readonly IFieldCollectionService _fieldCollectionService;

public WebChatAgentExecutorV2(
    // ... existing params ...
    IFieldCollectionService fieldCollectionService)  // ? ADD
{
    // ... existing assignments ...
    _fieldCollectionService = fieldCollectionService;
}
```

#### **Part 2: Handle fieldCollection action in ExecuteWithLogicAsync**

In the loop where you process action results, add:

```csharp
foreach (var action in logicResult.ActionResults)
{
    if (action.Action.Type?.ToLower() == "fieldCollection")  // ? ADD THIS
    {
        response.MessageText += await ProcessFieldCollectionAsync(action, chatSession);
    }
    else if (action.Action.Type?.ToLower() == "rag")
    {
        // existing code
    }
    // ... rest
}
```

#### **Part 3: Add the handler method**

```csharp
private async Task<string> ProcessFieldCollectionAsync(
    ActionExecutionResult action,
    ChatSession chatSession)
{
    // Deserialize config
    var config = JsonSerializer.Deserialize<FieldCollectionActionConfigDto>(
        action.Action.Config,
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

    if (config == null)
        return "Error processing field collection.";

    // Get fields from JSON config
    var fields = _fieldCollectionService.DeserializeFields(config.Fields);
    
    if (fields.Count == 0)
        return config.InitialMessage ?? "Please provide information.";

    // Load existing collected data (if any)
    Dictionary<string, string> collectedData = new();
    if (chatSession != null && !string.IsNullOrEmpty(chatSession.AppointmentAttributes))
    {
        try
        {
            collectedData = JsonSerializer.Deserialize<Dictionary<string, string>>(
                chatSession.AppointmentAttributes) ?? new();
        }
        catch { }
    }

    var response = new System.Text.StringBuilder();

    // If first turn, show greeting
    if (collectedData.Count == 0)
    {
        response.AppendLine(config.InitialMessage);
        response.AppendLine();
    }

    // Check if all fields collected
    if (_fieldCollectionService.AreAllFieldsCollected(fields, collectedData))
    {
        response.Append(config.CompletionMessage ?? "Thank you!");
    }
    else
    {
        // Show next field prompt
        response.Append(_fieldCollectionService.GetNextFieldPrompt(fields, collectedData));
    }

    return response.ToString();
}
```

---

## ?? How to Test

### 1. Copy the JSON config
Copy `agent-configuration-with-field-collection.json` to your Dataset's AgentLogic

### 2. Create appointment session
User says: "I want to schedule an appointment"

### 3. First turn
System should show:
```
I'd be happy to help you schedule an appointment! Let me collect some information from you.

**Full Name**

What is your full name?
```

### 4. Second turn
User says: "John Smith"
System should show:
```
**Email Address**

What is your email address?
```

### 5. Third turn  
User says: "john@example.com"
System should show:
```
**Phone Number**

What is your phone number?
```

### 6. Final turn
User says: "617-555-1234"
System should show:
```
Perfect! Thank you for providing your information.
```

Data stored as:
```json
{
  "customerName": "John Smith",
  "customerEmail": "john@example.com",
  "customerPhone": "617-555-1234"
}
```

---

## ?? Files Summary

| Status | File | What It Does |
|--------|------|--------------|
| ? | `FieldCollectionService.cs` | Handles all field validation and prompting logic |
| ? | `WebChatAgentLogicDto.cs` | DTOs for configuration (FieldDefinitionDto, FieldCollectionActionConfigDto) |
| ? | `agent-configuration-with-field-collection.json` | Example JSON showing field collection action |
| ? | `WebChatAgentExecutorV2.cs` | **NEEDS UPDATE** - Add fieldCollection handler |

---

## ?? Design Pattern

```
JSON Config (AgentLogic)
    ?
Paths (appointmentScheduling)
    ?
Actions (type: "fieldCollection")
    ?
Config (fields: [...], storageKey: "AppointmentAttributes")
    ?
WebChatAgentExecutorV2 reads config
    ?
FieldCollectionService processes each field
    ?
Prompts progressively (one per turn)
    ?
Stores in ChatSession.AppointmentAttributes
```

---

## ?? Architecture Benefits

1. **Configuration-Driven** - Change behavior by updating JSON
2. **Reusable** - Same service for surveys, leads, registrations
3. **Progressive** - Natural conversational flow (one field per message)
4. **Validated** - Email/phone/string patterns all validated
5. **Extensible** - Easy to add new field types or paths

---

## ?? References

- **Quick Guide:** FIELD_COLLECTION_QUICK_START.md
- **Metadata Design:** METADATA_DRIVEN_FIELD_COLLECTION_GUIDE.md
- **Location Clarification:** CUSTOM_FIELDS_LOCATION_CLARIFICATION.md
- **Example JSON:** agent-configuration-with-field-collection.json

---

**Ready to integrate?** The FieldCollectionService is ready to use. Just wire it into WebChatAgentExecutorV2!
