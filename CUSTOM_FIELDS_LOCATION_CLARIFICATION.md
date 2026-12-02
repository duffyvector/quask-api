# Custom Fields Location: Dataset vs. AgentLogic

## ? Answer: Custom Fields Belong in **AgentLogic** (Not Dataset)

Based on your architecture and the metadata-driven approach, custom field definitions should be located **within the paths defined in AgentLogic JSON**, not at the Dataset level.

---

## ?? Architecture Overview

```
Dataset Entity (Database)
??? Name
??? SystemPrompt
??? AgentType
??? AgentConfiguration     ? Global agent settings (not field collection)
??? AgentLogic JSON        ? WHERE CUSTOM FIELDS GO! ?
?   ??? paths
?       ??? appointmentScheduling
?           ??? actions
?               ??? type: "fieldCollection"
?                   ??? config: "{ fields: [...] }"   ? CUSTOM FIELDS HERE
??? StringReplacements
```

---

## ?? Why Custom Fields Go in AgentLogic

### 1. **Path-Specific Context**
Different paths may collect different fields:
- **Appointment path** ? Name, email, phone, date, time
- **Survey path** ? Satisfaction rating, feedback text
- **Lead capture path** ? Company name, industry, budget
- **Product inquiry path** ? No fields (RAG only)

### 2. **Metadata-Driven Design**
- All field definitions are **configuration** (JSON), not code
- Each action specifies what fields it needs to collect
- Multiple agents can be configured from same codebase

### 3. **Action-Level Configuration**
Fields are tied to actions, not the dataset:
```json
{
  "actions": [
    {
      "type": "fieldCollection",
      "config": "{
        \"fields\": [
          { \"fieldName\": \"customerName\", ... },
          { \"fieldName\": \"customerEmail\", ... }
        ]
      }"
    }
  ]
}
```

### 4. **Reusability**
- One Dataset can have multiple paths with different field collections
- Each path is independent and self-contained
- No global configuration pollution

---

## ?? Current Structure (Dataset Level)

```csharp
public class Dataset : FullAuditedEntity<Guid>
{
    public string Name { get; set; }
    public string SystemPrompt { get; set; }
    public string AgentConfiguration { get; set; }    // Global settings
    public string AgentLogic { get; set; }            // Paths with actions
    public string StringReplacements { get; set; }
}
```

? **NOT** recommended:
```csharp
// DON'T add this to Dataset
public string CustomFields { get; set; }
public string FieldDefinitions { get; set; }
```

---

## ? Correct Approach: Fields in AgentLogic

### JSON Structure

```json
{
  "version": "1.0",
  "name": "Multi-Path Agent",
  "paths": {
    "appointmentScheduling": {
      "id": "appointmentPath",
      "name": "Appointment Scheduling",
      "conditions": [...],
      "actions": [
        {
          "type": "fieldCollection",
          "config": "{
            \"collectionMode\": \"progressive\",
            \"initialMessage\": \"Let's schedule your appointment!\",
            \"fields\": [
              {
                \"fieldName\": \"customerName\",
                \"displayName\": \"Full Name\",
                \"prompt\": \"What is your full name?\",
                \"dataType\": \"string\",
                \"required\": true,
                \"validation\": \"{\\\"minLength\\\": 2, \\\"maxLength\\\": 100}\",
                \"order\": 1
              },
              {
                \"fieldName\": \"customerEmail\",
                \"displayName\": \"Email Address\",
                \"prompt\": \"What is your email address?\",
                \"dataType\": \"email\",
                \"required\": true,
                \"order\": 2
              }
            ],
            \"storageKey\": \"AppointmentAttributes\",
            \"completionMessage\": \"Perfect! Your appointment scheduled for {preferredDate} at {preferredTime}.\"
          }"
        }
      ]
    },
    "surveyPath": {
      "conditions": [...],
      "actions": [
        {
          "type": "fieldCollection",
          "config": "{
            \"fields\": [
              {
                \"fieldName\": \"satisfaction\",
                \"displayName\": \"Satisfaction Rating\",
                \"prompt\": \"On a scale of 1-5, how satisfied are you?\",
                \"dataType\": \"number\",
                \"required\": true,
                \"order\": 1
              }
            ],
            \"storageKey\": \"SurveyAttributes\"
          }"
        }
      ]
    }
  }
}
```

---

## ?? Data Flow

```
User Query
    ?
AgentLogic Evaluation
    ?
Path Matched (e.g., appointmentScheduling)
    ?
Action Evaluated (fieldCollection)
    ?
Read Field Definitions from Action Config
    ?
FieldCollectionService.DeserializeFields()
    ?
Progressive Collection
    ?
Store in ChatSession[storageKey] (AppointmentAttributes)
```

---

## ?? DTOs (Where Fields Are Defined)

### Action Config DTO (In ActionDto.Config)
```csharp
public class FieldCollectionActionConfigDto
{
    public string CollectionMode { get; set; }        // "progressive"
    public string InitialMessage { get; set; }
    public string Fields { get; set; }                // JSON array of FieldDefinitionDto
    public string StorageKey { get; set; }            // Where to store in ChatSession
    public string CompletionMessage { get; set; }
}

public class FieldDefinitionDto
{
    public string FieldName { get; set; }
    public string DisplayName { get; set; }
    public string Prompt { get; set; }
    public string DataType { get; set; }
    public bool Required { get; set; }
    public string Validation { get; set; }            // JSON
    public int Order { get; set; }
}
```

These are stored in the **nested JSON** within `ActionDto.Config`, not at the Dataset level.

---

## ??? Implementation Pattern

### Step 1: Parse AgentLogic
```csharp
var agentLogic = JsonSerializer.Deserialize<WebChatAgentLogicDto>(dataset.AgentLogic);
```

### Step 2: Match Path
```csharp
var matchedPath = agentLogic.Paths.FirstOrDefault(p => EvaluateConditions(p));
```

### Step 3: Get Action Config
```csharp
var fieldCollectionAction = matchedPath.Actions.FirstOrDefault(a => a.Type == "fieldCollection");
var config = JsonSerializer.Deserialize<FieldCollectionActionConfigDto>(fieldCollectionAction.Config);
```

### Step 4: Deserialize Fields
```csharp
var fields = _fieldCollectionService.DeserializeFields(config.Fields);
```

### Step 5: Collect & Store
```csharp
foreach (var field in fields)
{
    var nextPrompt = _fieldCollectionService.GetNextFieldPrompt(fields, collectedData);
    // ... collect from user
    _fieldCollectionService.StoreFieldValue(fieldName, value, collectedData);
}

// Store in ChatSession
chatSession.SetCollectedData(config.StorageKey, collectedData);
```

---

## ?? ChatSession Storage Pattern

Different paths can store to different attributes:

```csharp
public void SetCollectedData(string storageKey, Dictionary<string, string> data)
{
    var json = JsonSerializer.Serialize(data);
    
    switch (storageKey)
    {
        case "AppointmentAttributes":
            this.AppointmentAttributes = json;
            break;
        case "SurveyAttributes":
            this.SurveyAttributes = json;
            break;
        case "LeadAttributes":
            this.LeadAttributes = json;
            break;
        default:
            // Store in CustomAttributes for new agent types
            break;
    }
}
```

---

## ?? Why This Is Better Than Dataset-Level Fields

| Aspect | Dataset-Level (?) | AgentLogic-Level (?) |
|--------|-------------------|----------------------|
| **Flexibility** | Fixed for entire dataset | Different per path |
| **Reusability** | Hard to reuse config | Easy to copy paths |
| **Scaling** | Pollutes Dataset entity | Stays in config |
| **Multi-agent** | Conflicts between agents | Each agent independent |
| **Maintenance** | Hard to modify | JSON config only |
| **Testing** | Database changes required | JSON changes only |

---

## ?? Related Files to Implement

### DTO (In WebChatAgentLogicDto.cs)
- `FieldDefinitionDto` ? (add here)
- `FieldCollectionActionConfigDto` ? (add here)

### Service (New)
- `IFieldCollectionService` (interface)
- `FieldCollectionService` (implementation)

### Executor (Existing)
- `WebChatAgentExecutorV2.cs` (add field collection logic)

### No Changes Needed
- `Dataset.cs` - Leave as is
- `ChatSession.cs` - Just add storage methods

---

## ? Summary

**Custom fields should be defined IN AgentLogic paths because:**

1. ? Fields are action-specific, not dataset-specific
2. ? Multiple paths can have different field requirements
3. ? Follows metadata-driven architecture
4. ? No database schema changes needed
5. ? Easy to modify via JSON configuration
6. ? Supports multiple agents with different schemas

**Configuration flows downward:**
```
Dataset 
  ? AgentLogic 
    ? Paths 
      ? Actions 
        ? FieldCollectionActionConfigDto 
          ? Fields[] (Custom Field Definitions)
```

Not upward from Dataset to define fields globally.
