# WebChat Agent Declarative Logic System

## Overview

The WebChat Agent Declarative Logic System allows you to define agent behavior using **JSON configuration** instead of hard-coded C# logic. This enables:

? **No code changes** to add new routing rules  
? **Configuration-driven** decision trees  
? **Support for complex if/else logic**  
? **Easy to test and debug**  
? **YAML/JSON compatible**  
? **Different logic per dataset**  

---

## Architecture

```
User Input
    ?
Dataset.AgentLogic (JSON)
    ?
WebChatLogicEngine.EvaluateLogicAsync()
    ?
Matches Conditions?
    ?
    ??? Yes: Execute Actions
    ?       ?? RAG Search
    ?       ?? Appointment Scheduling
    ?       ?? Custom Redirect
    ?       ?? Data Transformation
    ?
    ??? No: Try Next Path
            ?
            No Match? Use Fallback
```

---

## Schema

### Top-Level Configuration

```json
{
  "version": "1.0",
  "name": "Window Sales Agent",
  "description": "Handles window product inquiries and appointments",
  
  "settings": {
    "maxContextChunks": 5,
    "similarityThreshold": 0.5,
    "temperature": 0.7,
    "maxTokens": 2048,
    "expandQueries": true,
    "includeSourceReferences": true
  },
  
  "paths": [
    { /* decision path objects */ }
  ],
  
  "fallback": { /* fallback path */ }
}
```

### Decision Path

```json
{
  "id": "path-1",
  "name": "Appointment Scheduling Path",
  
  "conditions": [
    {
      "type": "contains",
      "target": "userInputLower",
      "value": "schedule appointment",
      "operator": "and"
    }
  ],
  
  "actions": [
    {
      "type": "appointment",
      "config": {
        "step": "start"
      },
      "outputVar": "appointmentResult"
    }
  ],
  
  "nestedPaths": [ /* for if/else logic */ ]
}
```

---

## Condition Types

### `contains`
Checks if target contains the value (case-insensitive)
```json
{
  "type": "contains",
  "target": "userInputLower",
  "value": "windows"
}
```

### `matches`
Regex pattern matching
```json
{
  "type": "matches",
  "target": "userInput",
  "value": "^(schedule|book|reserve).*appointment"
}
```

### `equals`
Exact match (case-insensitive)
```json
{
  "type": "equals",
  "target": "userInputLower",
  "value": "hello"
}
```

### `greaterThan` / `lessThan`
Numeric comparison
```json
{
  "type": "greaterThan",
  "target": "queryLength",
  "value": 10
}
```

### `hasProperty`
Check if object has property
```json
{
  "type": "hasProperty",
  "target": "userData",
  "value": "previousOrders"
}
```

### `in`
Check if value is in a list
```json
{
  "type": "in",
  "target": "userInputLower",
  "value": ["windows", "doors", "siding"]
}
```

### `startsWith` / `endsWith`
String prefix/suffix matching
```json
{
  "type": "startsWith",
  "target": "userInputLower",
  "value": "how"
}
```

---

## Action Types

### `rag` - Retrieval-Augmented Generation
Search knowledge base and call AI
```json
{
  "type": "rag",
  "config": {
    "query": "{userInput}",
    "topK": 5,
    "similarityThreshold": 0.5,
    "promptTemplate": "Based on the following context, answer: {userInput}"
  },
  "outputVar": "ragResult"
}
```

### `appointment` - Appointment Scheduling
Route to appointment scheduling flow
```json
{
  "type": "appointment",
  "config": {
    "step": "start",
    "message": "Let me help you schedule an appointment!"
  },
  "outputVar": "appointmentResult"
}
```

### `redirect` - Route to Different Handler
Redirect to another agent or service
```json
{
  "type": "redirect",
  "config": {
    "target": "dashboard",
    "parameters": {
      "chartType": "sales",
      "period": "monthly"
    }
  },
  "outputVar": "redirectResult"
}
```

### `transform` - Data Transformation
Filter, map, or modify data
```json
{
  "type": "transform",
  "config": {
    "type": "filter",
    "input": "ragResult",
    "expression": "WHERE confidence > 0.8"
  },
  "outputVar": "transformedResult"
}
```

### `aggregate` - Combine Multiple Sources
Merge results from multiple queries
```json
{
  "type": "aggregate",
  "config": {
    "sources": ["ragResult1", "ragResult2", "ragResult3"],
    "method": "priority",
    "priority": ["ragResult1", "ragResult2", "ragResult3"]
  },
  "outputVar": "aggregatedResult"
}
```

---

## Examples

### Example 1: Simple Appointment Routing

```json
{
  "version": "1.0",
  "name": "Simple Appointment Agent",
  
  "settings": {
    "maxContextChunks": 5,
    "similarityThreshold": 0.5
  },
  
  "paths": [
    {
      "id": "appointment-path",
      "name": "Detect Appointment Requests",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["schedule", "appointment", "book", "reserve"]
        }
      ],
      "actions": [
        {
          "type": "appointment",
          "config": {
            "step": "start"
          }
        }
      ]
    }
  ],
  
  "fallback": {
    "id": "rag-fallback",
    "name": "Default RAG Search",
    "actions": [
      {
        "type": "rag",
        "config": {
          "query": "{userInput}",
          "topK": 5
        }
      }
    ]
  }
}
```

### Example 2: Complex Multi-Path Logic

```json
{
  "version": "1.0",
  "name": "Advanced Product Agent",
  "description": "Routes product inquiries based on type",
  
  "paths": [
    {
      "id": "windows-inquiry",
      "name": "Windows Product Inquiry",
      "conditions": [
        {
          "type": "contains",
          "target": "userInputLower",
          "value": "window",
          "operator": "and"
        },
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["cost", "price", "warranty", "material"],
          "operator": "or"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "windows {query_topic}",
            "topK": 3,
            "similarityThreshold": 0.6,
            "promptTemplate": "You are a window sales expert. Answer: {userInput}"
          },
          "outputVar": "windowContext"
        },
        {
          "type": "transform",
          "config": {
            "type": "filter",
            "input": "windowContext",
            "expression": "CONFIDENCE > 0.7"
          },
          "outputVar": "filteredContext"
        }
      ]
    },
    
    {
      "id": "doors-inquiry",
      "name": "Doors Product Inquiry",
      "conditions": [
        {
          "type": "contains",
          "target": "userInputLower",
          "value": "door"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "doors {query_topic}",
            "topK": 5
          }
        }
      ]
    },
    
    {
      "id": "appointment-flow",
      "name": "Appointment Scheduling",
      "conditions": [
        {
          "type": "matches",
          "target": "userInput",
          "value": "^(schedule|book|when|available).*(appointment|visit|consultation)"
        }
      ],
      "actions": [
        {
          "type": "appointment",
          "config": {
            "step": "start"
          }
        }
      ]
    }
  ],
  
  "fallback": {
    "id": "general-rag",
    "name": "General Knowledge Search",
    "actions": [
      {
        "type": "rag",
        "config": {
          "query": "{userInput}",
          "topK": 5,
          "similarityThreshold": 0.4
        }
      }
    ]
  }
}
```

### Example 3: Nested If/Else Logic

```json
{
  "id": "advanced-appointment",
  "name": "Smart Appointment Detection",
  "conditions": [
    {
      "type": "contains",
      "target": "userInputLower",
      "value": "appointment"
    }
  ],
  "actions": [
    {
      "type": "appointment",
      "config": {
        "step": "start"
      }
    }
  ],
  "nestedPaths": [
    {
      "id": "urgent-appointment",
      "name": "Urgent Appointment Request",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["urgent", "asap", "today", "emergency"]
        }
      ],
      "actions": [
        {
          "type": "appointment",
          "config": {
            "step": "start",
            "message": "I see this is urgent! Let me find the fastest available slots."
          }
        }
      ]
    },
    
    {
      "id": "regular-appointment",
      "name": "Regular Appointment Request",
      "actions": [
        {
          "type": "appointment",
          "config": {
            "step": "start",
            "message": "I'd be happy to help you schedule an appointment."
          }
        }
      ]
    }
  ]
}
```

### Example 4: Multi-Source Aggregation

```json
{
  "id": "comprehensive-inquiry",
  "name": "Comprehensive Product & Availability Check",
  "conditions": [
    {
      "type": "contains",
      "target": "userInput",
      "value": "available"
    }
  ],
  "actions": [
    {
      "type": "rag",
      "config": {
        "query": "product details {userInput}",
        "topK": 3
      },
      "outputVar": "productDetails"
    },
    {
      "type": "rag",
      "config": {
        "query": "pricing inventory {userInput}",
        "topK": 3
      },
      "outputVar": "inventoryInfo"
    },
    {
      "type": "rag",
      "config": {
        "query": "shipping delivery {userInput}",
        "topK": 2
      },
      "outputVar": "shippingInfo"
    },
    {
      "type": "aggregate",
      "config": {
        "sources": ["productDetails", "inventoryInfo", "shippingInfo"],
        "method": "priority",
        "priority": ["productDetails", "inventoryInfo", "shippingInfo"]
      },
      "outputVar": "comprehensiveResult"
    }
  ]
}
```

---

## Target Values

| Target | Description | Example |
|--------|-------------|---------|
| `userInput` | Original user input | "Schedule appointment for windows" |
| `userInputLower` | Lowercase user input | "schedule appointment for windows" |
| `context` | Full context object | `{ "datasetId": "...", "userData": {...} }` |
| `time` | Current datetime | `2025-05-27T14:30:00Z` |
| `userData` | User data from context | `{ "previousOrders": [...] }` |
| Custom | Any key in context | `{ "customVar": "value" }` |

---

## Condition Operators

| Operator | Meaning |
|----------|---------|
| `and` | Both conditions must be true |
| `or` | At least one condition must be true |

### Negate

Use `"negate": true` to invert a condition:

```json
{
  "type": "contains",
  "target": "userInputLower",
  "value": "urgent",
  "negate": true  // Matches if does NOT contain "urgent"
}
```

---

## Usage in Code

### Store Configuration

```csharp
var dataset = new Dataset
{
    Name = "Window Sales Agent",
    AgentType = "WebChat",
    AgentLogic = JsonSerializer.Serialize(new WebChatAgentLogicDto
    {
        Name = "Window Sales",
        Version = "1.0",
        Settings = new AgentSettingsDto { MaxContextChunks = 5 },
        Paths = new List<DecisionPathDto> { ... }
    })
};

await _datasetRepository.InsertAsync(dataset);
```

### Retrieve and Execute

```csharp
var dataset = await _datasetRepository.GetAsync(datasetId);
var response = await _webChatAgentExecutor.ExecuteAsync(dataset, userPrompt);
```

---

## Migration Guide

### From Hard-Coded Logic

**Before (C# Hard-Coded):**
```csharp
if (userPrompt.ToLower().Contains("appointment"))
{
    return await HandleAppointmentSchedulingAsync(userPrompt);
}
else if (userPrompt.ToLower().Contains("window"))
{
    return await HandleWindowInquiry(userPrompt);
}
```

**After (JSON Configuration):**
```json
{
  "paths": [
    {
      "id": "appointment",
      "conditions": [
        {
          "type": "contains",
          "target": "userInputLower",
          "value": "appointment"
        }
      ],
      "actions": [
        { "type": "appointment", "config": { "step": "start" } }
      ]
    },
    {
      "id": "windows",
      "conditions": [
        {
          "type": "contains",
          "target": "userInputLower",
          "value": "window"
        }
      ],
      "actions": [
        { "type": "rag", "config": { "query": "{userInput}" } }
      ]
    }
  ]
}
```

---

## YAML Alternative

The schema also supports YAML for readability:

```yaml
version: "1.0"
name: "Window Sales Agent"

settings:
  maxContextChunks: 5
  similarityThreshold: 0.5

paths:
  - id: "appointment"
    name: "Appointment Path"
    conditions:
      - type: "contains"
        target: "userInputLower"
        value: "appointment"
    actions:
      - type: "appointment"
        config:
          step: "start"

fallback:
  id: "default-rag"
  actions:
    - type: "rag"
      config:
        query: "{userInput}"
```

---

## Best Practices

1. **Start Simple**: Begin with basic conditions and add complexity gradually
2. **Use Consistent Naming**: Keep path names descriptive and unique
3. **Order by Specificity**: Put specific conditions before general ones
4. **Always Have Fallback**: Provide a fallback path to handle unmatched queries
5. **Test Conditions**: Use simple conditions first before complex regex
6. **Document Complex Paths**: Add descriptions to nested paths
7. **Monitor Performance**: Log execution times for slow conditions
8. **Version Your Logic**: Increment version number when making changes

---

## Troubleshooting

### Condition Not Matching

1. Check `userInputLower` vs `userInput` (case sensitivity)
2. Verify the target field exists in context
3. Use simpler conditions first (e.g., `contains` before `matches`)
4. Enable logging to see condition evaluation

### Actions Not Executing

1. Ensure conditions are met before actions
2. Check `stopOnError` flag on previous actions
3. Verify action configuration is valid JSON
4. Look for errors in execution logs

---

## Summary

? JSON-based declarative logic  
? No C# code changes needed  
? Complex routing with if/else  
? Easy to test and debug  
? Different logic per dataset  
? YAML compatible  

This system enables you to build sophisticated agent behaviors without touching the codebase!

