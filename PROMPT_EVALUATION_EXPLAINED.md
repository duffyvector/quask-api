# Direct Answer: How the Prompt Gets Evaluated

## Your Question

> Does the prompt get converted to a Vector and an "intent" and then put through the logic or does it evaluate the text of the prompt for keywords?

---

## The Answer

### ? TEXT-BASED KEYWORD MATCHING (Simple String Operations)

**NOT vectors. NOT ML. NOT intent extraction.**

Just basic text matching:

```
1. User input: "I want to schedule an appointment"
   ?
2. Convert to lowercase: "i want to schedule an appointment"
   ?
3. For each path's conditions, check:
   - Does the lowercase input contain "schedule"? YES ?
   - Does the lowercase input contain "appointment"? YES ?
   - Condition matches!
   ?
4. Execute the path's actions
```

---

## The Evaluation Process

### Step 1: Input Preparation

```csharp
// WebChatLogicEngine.cs - Line ~100

result.Variables["userInput"] = userInput;
result.Variables["userInputLower"] = userInput?.ToLower() ?? string.Empty;
```

Input is lowercased ONCE. No vectors, no embedding calls.

### Step 2: Condition Evaluation

```csharp
// WebChatLogicEngine.cs - EvaluateCondition()

var conditionType = condition.Type?.ToLower() ?? "contains";  // "in"
var target = condition.Target?.ToLower() ?? "userinput";      // "userInputLower"
var value = GetTargetValue(target, userInput, context);       // The lowercased input

bool result = conditionType switch
{
    "in" => IsInList(value?.ToString() ?? string.Empty, ParseStringArrayValue(conditionValue)),
    // ?
    // Just checks: Does value contain any of these strings?
    ...
};
```

### Step 3: Keywords Matching

```csharp
// In "in" condition type:

private bool IsInList(string value, List<object> list)
{
    return list?.Any(item => string.Equals(
        value,                    // "i want to schedule an appointment"
        item?.ToString(),         // "schedule" or "appointment"
        StringComparison.OrdinalIgnoreCase
    )) ?? false;
}
```

**This just checks:**
- Is "schedule" anywhere in "i want to schedule an appointment"? ? YES
- Is "appointment" anywhere in "i want to schedule an appointment"? ? YES

---

## Example Flow

### Input: "I want to schedule an appointment"

```
WebChatLogicEngine.EvaluateLogicAsync()
?? Lowercase: "i want to schedule an appointment"
??
?? Path 1: appointmentScheduling
?  ?? Condition: "in" / "userInputLower" / "[\"schedule\", \"appointment\"]"
?     ?? Check: contains "schedule"? 
?     ?  "i want to schedule an appointment".contains("schedule") = TRUE ?
?     ?
?     ?? MATCH! Execute actions
?        ?? Action type: "fieldCollection"
?           ?? Show first field: "What is your full name?"
?
?? Path 2: productInquiry (NOT CHECKED - already matched)
?  
?? Result: SUCCESS - Appointment path executed
```

### Input: "Tell me about your products"

```
WebChatLogicEngine.EvaluateLogicAsync()
?? Lowercase: "tell me about your products"
??
?? Path 1: appointmentScheduling
?  ?? Condition: "in" / "userInputLower" / "[\"schedule\", \"appointment\"]"
?     ?? Check: contains "schedule"? FALSE
?     ?? Check: contains "appointment"? FALSE
?     ?? NO MATCH - continue to next path
?
?? Path 2: productInquiry
?  ?? Condition: "in" / "userInputLower" / "[\"product\", \"window\", \"price\"]"
?     ?? Check: contains "product"? 
?     ?  "tell me about your products".contains("product") = TRUE ?
?     ?
?     ?? MATCH! Execute actions
?        ?? Action type: "rag"
?           ?? Search knowledge base for "Tell me about your products"
?
?? Result: SUCCESS - Product inquiry path executed
```

---

## Processing Steps (Code Level)

### No Vectors Involved

```csharp
// Step 1: Parse user input (NO VECTORS)
string userInput = "I want to schedule an appointment";
string userInputLower = userInput.ToLower();
// Result: "i want to schedule an appointment"

// Step 2: Parse logic config (NO VECTORS)
var logic = JsonSerializer.Deserialize<WebChatAgentLogicDto>(agentLogicJson);
// Result: Logic object with paths and conditions

// Step 3: Evaluate conditions (NO VECTORS)
foreach (var path in logic.Paths)
{
    foreach (var condition in path.Conditions)
    {
        // Check: Does lowercase input contain keywords?
        if (userInputLower.Contains("schedule"))  // Simple string.Contains()
        {
            // Execute this path's actions
        }
    }
}

// Step 4: Execute actions (NO VECTORS)
if (action.Type == "fieldCollection")
{
    // Show field prompts
}
```

---

## Why No Vectors?

### Advantages of Text Matching

| Aspect | Benefit |
|--------|---------|
| **Speed** | ? Instant (no API calls) |
| **Reliability** | ?? 100% predictable |
| **Cost** | ?? Free (no ML API costs) |
| **Simplicity** | ?? Easy to debug and tune |
| **Reliability** | ? Works offline |

### When Vectors ARE Used

Vectors are only used in the **RAG action** to find similar knowledge chunks:

```csharp
// Only here - when searching knowledge base:
var chunks = await _knowledgeChunksAppService.FindSimilarChunksAsync(input);
// ? This uses vector search
// But routing (which path to take) is still text-based
```

---

## Your JSON Problem

Your JSON has `keywords` field, which suggests you expected the engine to use them:

```json
{
  "appointmentScheduling": {
    "keywords": ["schedule", "appointment"],  // ? This isn't used by engine
    "requiredCollectionFields": [...]
  }
}
```

**But the engine doesn't read `keywords`.** It reads `conditions`:

```json
{
  "id": "appointmentScheduling",
  "conditions": [
    {
      "type": "in",
      "target": "userInputLower",
      "value": "[\"schedule\", \"appointment\"]"  // ? This is used
    }
  ]
}
```

---

## The Real Issue

The engine is looking for:

```
path.Conditions (array of ConditionDto)
```

But your JSON has:

```
path.keywords (array of strings)
path.requiredCollectionFields (array of FieldDefinitionDto)
```

So when the engine tries to evaluate conditions:

```csharp
if (!EvaluateConditionGroup(path.Conditions, ...))  // path.Conditions = NULL
{
    return false;  // Path doesn't match (because no conditions to check)
}
```

---

## Summary

```
???????????????????????????????????????????
? How Prompt Evaluation Works             ?
???????????????????????????????????????????
?                                         ?
? 1. Lowercase the input                 ?
?    "I want to schedule" ? lowercase     ?
?                                         ?
? 2. Read conditions from JSON            ?
?    condition.value = ["schedule", ...]  ?
?                                         ?
? 3. String matching (simple!)            ?
?    Does input.contains("schedule")?     ?
?                                         ?
? 4. If match: execute actions            ?
?    type: "fieldCollection"              ?
?                                         ?
? NO VECTORS · NO ML · NO INTENT EXTRACTION
?                                         ?
???????????????????????????????????????????
```

---

## What You Need to Do

1. Convert your JSON to have `conditions` and `actions`
2. Don't use `keywords` - use `conditions` with `type: "in"`
3. Test with: "I want to schedule an appointment"
4. Should see: First field prompt

Use the production-ready JSON from:
`src/vectorapp.Web.Host/wwwroot/app/samples/agent-configuration-production-ready.json`

