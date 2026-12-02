# WebChat Declarative Logic - Quick Reference

## 30-Second Overview

Instead of writing C# code, define agent behavior as JSON:

```json
{
  "paths": [
    {
      "conditions": [{ "type": "contains", "target": "userInputLower", "value": "schedule" }],
      "actions": [{ "type": "appointment", "config": { "step": "start" } }]
    }
  ],
  "fallback": {
    "actions": [{ "type": "rag", "config": { "query": "{userInput}" } }]
  }
}
```

Store in `Dataset.AgentLogic` ? Done! No C# changes needed.

---

## Common Patterns

### Pattern 1: Route by Keyword

```json
{
  "id": "appointment-path",
  "conditions": [{
    "type": "in",
    "target": "userInputLower",
    "value": ["schedule", "book", "reserve"]
  }],
  "actions": [{
    "type": "appointment",
    "config": { "step": "start" }
  }]
}
```

### Pattern 2: RAG Search with Custom Query

```json
{
  "id": "windows-search",
  "conditions": [{
    "type": "contains",
    "target": "userInputLower",
    "value": "window"
  }],
  "actions": [{
    "type": "rag",
    "config": {
      "query": "windows pricing warranty installation",
      "topK": 5,
      "similarityThreshold": 0.6
    }
  }]
}
```

### Pattern 3: If/Else with Nested Paths

```json
{
  "conditions": [{
    "type": "contains",
    "target": "userInputLower",
    "value": "appointment"
  }],
  "nestedPaths": [
    {
      "id": "urgent",
      "conditions": [{ "type": "in", "target": "userInputLower", "value": ["urgent", "asap"] }],
      "actions": [{ "type": "appointment", "config": { "step": "start", "message": "Priority booking!" } }]
    },
    {
      "id": "normal",
      "actions": [{ "type": "appointment", "config": { "step": "start" } }]
    }
  ]
}
```

### Pattern 4: Multiple RAG Searches + Combine

```json
{
  "actions": [
    {
      "type": "rag",
      "config": { "query": "features benefits", "topK": 3 },
      "outputVar": "features"
    },
    {
      "type": "rag",
      "config": { "query": "pricing cost", "topK": 3 },
      "outputVar": "pricing"
    },
    {
      "type": "aggregate",
      "config": {
        "sources": ["features", "pricing"],
        "method": "priority",
        "priority": ["features", "pricing"]
      }
    }
  ]
}
```

---

## Condition Cheat Sheet

| Type | Example | Use Case |
|------|---------|----------|
| `contains` | `"value": "windows"` | Keyword detection |
| `matches` | `"value": "^(book\|schedule)"` | Pattern matching |
| `equals` | `"value": "hello"` | Exact match |
| `in` | `"value": ["a", "b", "c"]` | Multiple keywords |
| `startsWith` | `"value": "how"` | Question detection |
| `greaterThan` | `"value": 100` | Numeric comparison |
| `hasProperty` | `"value": "orders"` | Object property check |

---

## Action Cheat Sheet

| Type | Config | Purpose |
|------|--------|---------|
| `rag` | `{ "query": "...", "topK": 5 }` | Search knowledge base |
| `appointment` | `{ "step": "start" }` | Schedule appointment |
| `redirect` | `{ "target": "dashboard" }` | Route to other handler |
| `transform` | `{ "type": "filter" }` | Filter/modify data |
| `aggregate` | `{ "sources": [...] }` | Combine multiple sources |

---

## Minimal Example

```json
{
  "version": "1.0",
  "name": "My Agent",
  "paths": [
    {
      "id": "appointment",
      "conditions": [{ "type": "contains", "target": "userInputLower", "value": "schedule" }],
      "actions": [{ "type": "appointment", "config": { "step": "start" } }]
    }
  ],
  "fallback": {
    "id": "default",
    "actions": [{ "type": "rag", "config": { "query": "{userInput}" } }]
  }
}
```

---

## Store in Database

```csharp
var logic = new WebChatAgentLogicDto
{
    Name = "My Agent",
    Version = "1.0",
    Paths = new List<DecisionPathDto> { ... }
};

dataset.AgentLogic = JsonSerializer.Serialize(logic);
await _datasetRepository.UpdateAsync(dataset);
```

---

## Or Store as JSON String

```csharp
dataset.AgentLogic = @"
{
  ""version"": ""1.0"",
  ""name"": ""My Agent"",
  ""paths"": [
    {
      ""id"": ""path1"",
      ""conditions"": [{
        ""type"": ""contains"",
        ""target"": ""userInputLower"",
        ""value"": ""schedule""
      }],
      ""actions"": [{
        ""type"": ""appointment"",
        ""config"": { ""step"": ""start"" }
      }]
    }
  ]
}";

await _datasetRepository.UpdateAsync(dataset);
```

---

## Testing Conditions

| Condition | User Input | Result |
|-----------|-----------|--------|
| `{"type": "contains", "value": "schedule"}` | "I want to schedule an appointment" | ? Match |
| `{"type": "contains", "value": "schedule"}` | "Can you help me book?" | ? No match |
| `{"type": "in", "value": ["schedule", "book", "reserve"]}` | "Can you help me book?" | ? Match |
| `{"type": "matches", "value": "^(how\|what)"}` | "How do I get started?" | ? Match |
| `{"type": "startsWith", "value": "do you"}` | "do you have windows?" | ? Match |

---

## Common Queries

**Q: How do I add a new rule without changing code?**  
A: Add a new path object to `dataset.AgentLogic` JSON.

**Q: How do I test a condition?**  
A: Run the agent with a test input; logs show condition evaluation.

**Q: Can I use AND/OR logic?**  
A: Yes, use `"operator": "and"` or `"operator": "or"` between conditions.

**Q: How do I route based on multiple keywords?**  
A: Use `"type": "in"` with an array of values.

**Q: How do I use regex?**  
A: Use `"type": "matches"` with a regex pattern.

---

## Variables You Can Use

| Variable | Description | Example |
|----------|-------------|---------|
| `{userInput}` | Original input | "How much for windows?" |
| `{userInputLower}` | Lowercase input | "how much for windows?" |

---

## File Locations

- **Logic Engine**: `src/vectorapp.Application/Configuration/Agents/WebChatLogicEngine.cs`
- **DTOs**: `src/vectorapp.Application.Shared/Configuration/Dtos/WebChatAgentLogicDto.cs`
- **Executor V2**: `src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutorV2.cs`
- **Docs**: `WEBCHAT_AGENT_DECLARATIVE_LOGIC_SYSTEM.md`

---

## Next Steps

1. ? Create `WebChatAgentLogicDto` in Dataset
2. ? Run migration to add `AgentLogic` column
3. Create logic config in UI
4. Call `WebChatAgentExecutorV2` instead of V1
5. Test and iterate

---

## Example: Complete Agent

```json
{
  "version": "1.0",
  "name": "Window Sales Agent",
  "description": "Handles window product queries and appointments",
  
  "settings": {
    "maxContextChunks": 5,
    "similarityThreshold": 0.5,
    "temperature": 0.7
  },
  
  "paths": [
    {
      "id": "appointment",
      "name": "Appointment Requests",
      "conditions": [{
        "type": "in",
        "target": "userInputLower",
        "value": ["schedule", "book", "reserve", "appointment"]
      }],
      "actions": [{
        "type": "appointment",
        "config": { "step": "start" }
      }]
    },
    {
      "id": "windows",
      "name": "Windows Inquiry",
      "conditions": [{
        "type": "contains",
        "target": "userInputLower",
        "value": "window"
      }],
      "actions": [{
        "type": "rag",
        "config": {
          "query": "windows pricing warranty installation",
          "topK": 5,
          "similarityThreshold": 0.6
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

That's it! No C# changes needed. All logic lives in `Dataset.AgentLogic` JSON.

