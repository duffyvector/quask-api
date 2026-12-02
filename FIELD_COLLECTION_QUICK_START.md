# How to Prompt for Name, Email, and Phone - Quick Guide

## ? What You Just Did

1. **Created FieldCollectionService** - A reusable service that handles progressive field collection
2. **Added DTOs** - `FieldDefinitionDto` and `FieldCollectionActionConfigDto` for configuration
3. **Created JSON config** - Example JSON with field collection action for appointments
4. **Now integrate into executor** - Wire everything together

---

## ?? Step-by-Step for Your Appointment Path

### Your JSON Config (Already Created)

```json
{
  "paths": {
    "appointmentScheduling": {
      "actions": [
        {
          "type": "fieldCollection",
          "config": "{
            \"collectionMode\": \"progressive\",
            \"initialMessage\": \"I'd be happy to help you schedule an appointment!\",
            \"fields\": \"[
              { \"fieldName\": \"customerName\", \"displayName\": \"Full Name\", \"prompt\": \"What is your full name?\", \"dataType\": \"string\", \"required\": true, \"order\": 1 },
              { \"fieldName\": \"customerEmail\", \"displayName\": \"Email Address\", \"prompt\": \"What is your email address?\", \"dataType\": \"email\", \"required\": true, \"order\": 2 },
              { \"fieldName\": \"customerPhone\", \"displayName\": \"Phone Number\", \"prompt\": \"What is your phone number?\", \"dataType\": \"phone\", \"required\": true, \"order\": 3 }
            ]\",
            \"storageKey\": \"AppointmentAttributes\",
            \"completionMessage\": \"Perfect! Thank you for providing your information.\"
          }",
          "outputVar": "appointmentFieldsCollected"
        }
      ]
    }
  }
}
```

### How It Works

**User says:** "I want to schedule an appointment"

?

**System matches condition** ? appointmentPath

?

**Executes fieldCollection action** with 3 fields:

1. **First turn:** Shows "What is your full name?" ? User responds ? Stored as `customerName`
2. **Second turn:** Shows "What is your email address?" ? User responds ? Stored as `customerEmail`
3. **Third turn:** Shows "What is your phone number?" ? User responds ? Stored as `customerPhone`

?

**All fields collected** ? Message: "Perfect! Thank you..."

?

**Data stored** in `ChatSession.AppointmentAttributes` as JSON

---

## ?? Next: Wire Into WebChatAgentExecutorV2

You need to update `WebChatAgentExecutorV2.cs` to:

1. Inject `IFieldCollectionService`
2. Handle "fieldCollection" action type
3. Manage progressive collection state

Here's the pattern:

```csharp
public class WebChatAgentExecutorV2 : vectorappAppServiceBase, IAgentExecutor, ITransientDependency
{
    private readonly IFieldCollectionService _fieldCollectionService;

    public WebChatAgentExecutorV2(
        IRepository<Dataset, Guid> datasetRepository,
        IKnowledgeChunksAppService knowledgeChunksAppService,
        IAppConfigurationAccessor appConfigurationAccessor,
        IAppointmentLocationService appointmentLocationService,
        IWebChatLogicEngine logicEngine,
        IFieldCollectionService fieldCollectionService)  // ? ADD THIS
    {
        // ... existing code ...
        _fieldCollectionService = fieldCollectionService;
    }

    // In ExecuteWithLogicAsync, when processing actions:
    
    foreach (var action in logicResult.ActionResults)
    {
        try
        {
            if (action.Action.Type?.ToLower() == "fieldCollection")  // ? ADD THIS CASE
            {
                response.MessageText += await ProcessFieldCollectionAsync(action, chatSession);
            }
            else if (action.Action.Type?.ToLower() == "rag")
            {
                response.MessageText += await ProcessRagActionAsync(action, dataset.Id);
            }
            // ... rest of handlers ...
        }
    }

    private async Task<string> ProcessFieldCollectionAsync(
        ActionExecutionResult action,
        ChatSession chatSession)
    {
        var config = JsonSerializer.Deserialize<FieldCollectionActionConfigDto>(
            action.Action.Config,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (config == null)
            return "Error processing field collection.";

        // Get field definitions from config
        var fields = _fieldCollectionService.DeserializeFields(config.Fields);
        
        if (fields.Count == 0)
            return config.InitialMessage ?? "Please provide information.";

        // Initialize collection data
        var collectedData = new Dictionary<string, string>();
        
        // If this is first turn, show initial message + first field
        var response = new System.Text.StringBuilder();
        
        if (string.IsNullOrEmpty(chatSession.AppointmentAttributes))
        {
            // First turn - show greeting and first field
            response.AppendLine(config.InitialMessage);
            response.AppendLine();
            response.Append(_fieldCollectionService.GetNextFieldPrompt(fields, collectedData));
        }
        else
        {
            // Already collecting - deserialize previous data
            try
            {
                collectedData = JsonSerializer.Deserialize<Dictionary<string, string>>(
                    chatSession.AppointmentAttributes) 
                    ?? new Dictionary<string, string>();
            }
            catch { }

            if (_fieldCollectionService.AreAllFieldsCollected(fields, collectedData))
            {
                // All done - show completion message
                response.Append(config.CompletionMessage);
            }
            else
            {
                // Show next field
                response.Append(_fieldCollectionService.GetNextFieldPrompt(fields, collectedData));
            }
        }

        return response.ToString();
    }
}
```

---

## ??? File Locations

| File | Purpose |
|------|---------|
| `FieldCollectionService.cs` | ? Created - Handles field validation & prompts |
| `WebChatAgentLogicDto.cs` | ? Updated - Added FieldDefinitionDto & FieldCollectionActionConfigDto |
| `agent-configuration-with-field-collection.json` | ? Created - Example config with fieldCollection action |
| `WebChatAgentExecutorV2.cs` | ? TODO - Wire in field collection handling |

---

## ?? Key Points

? **Progressive Collection** - One field per message, conversational flow

? **Validation** - Email, phone, string patterns all validated

? **Configurable** - Entire flow defined in JSON, no code changes needed

? **Reusable** - Same service works for surveys, leads, any form

? **Storage** - Collected data stored in `ChatSession.AppointmentAttributes`

? **Flexible** - Easily add more fields or different paths

---

## ?? Example Flow

```
User: "I want to schedule an appointment"
System: "I'd be happy to help you schedule an appointment! Let me collect some information from you.

**Full Name**

What is your full name?"

User: "John Smith"
System: "**Email Address**

What is your email address?"

User: "john@example.com"
System: "**Phone Number**

What is your phone number?"

User: "617-555-1234"
System: "Perfect! Thank you for providing your information.
[All data now stored in ChatSession.AppointmentAttributes]"
```

---

## ?? Next Steps

1. Update `WebChatAgentExecutorV2.cs` to handle fieldCollection actions
2. Update `WebChatLogicEngine.cs` if needed to deserialize FieldCollectionActionConfigDto
3. Test with the JSON config
4. Add more fields or paths as needed
5. Integrate with ChatSession persistence

Need help with step 1? Let me know!
