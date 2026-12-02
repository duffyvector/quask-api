# Option A: Node-Based GuidedFlow Architecture

## What You Asked For ?

> "Does this model A have a node type for asking multi answer question, so that the choice follows a case statement? So that if a user answers a question that are you interested in Windows, Doors, Siding, etc, each answer follows a path?"

**YES!** This is exactly what the **`SwitchNode`** does. It's a case/switch statement node.

---

## The SwitchNode: Your Router

The `SwitchNode` is a **decision/routing node** that:
1. ? Evaluates a variable (the user's previous answer)
2. ? Matches it against route keys
3. ? Sends the user to different next nodes based on their answer
4. ? Has a default path if no match

Think of it as:

```csharp
// What a SwitchNode does in pseudocode:
switch (productType) {
    case "Windows":
        goto windows-path;
    case "Doors":
        goto doors-path;
    case "Skylights":
        goto skylights-path;
    case "Get Quote":
        goto quote-path;
    default:
        goto unknown-product-message;
}
```

---

## How It Works in Practice

### Step 1: User Selects From InputNode

```json
{
  "id": "product-type-question",
  "type": "input",
  "name": "Ask Product Type",
  "prompt": "What type of product are you interested in?",
  "fieldType": "select",
  "variableName": "productType",
  "options": ["Windows", "Doors", "Skylights", "Get Quote"],
  "nextNodeId": null,
  "switchNodeId": "product-router"  // ? Link to switch node
}
```

**User selects:** "Windows"
? Value stored in `productType` variable = "Windows"
? Next node = `product-router` (the SwitchNode)

### Step 2: SwitchNode Routes Based on Answer

```json
{
  "id": "product-router",
  "type": "switch",
  "name": "Route by Product Type",
  "variableName": "productType",          // ? Which variable to check?
  "matchType": "exact",                   // ? How to match?
  "caseSensitive": false,                 // ? Case sensitivity
  "routes": {
    "Windows": "windows-path-message",     // ? If Windows, go here
    "Doors": "doors-path-message",         // ? If Doors, go here
    "Skylights": "skylights-path-message", // ? If Skylights, go here
    "Get Quote": "quote-path-message"      // ? If Get Quote, go here
  },
  "defaultNodeId": "unknown-product-message"  // ? If no match, go here
}
```

**Matching logic:**
- Check `productType` variable (= "Windows")
- Look for "Windows" in routes dictionary
- Found! ? Route to "windows-path-message"
- User is sent to Windows node ?

### Step 3: User Follows Their Path

```
Windows path ?
  "Great! You're interested in Windows. ??
   Let me ask you about your specific window issue."
  ?
  Ask about window issue (another InputNode)
  ?
  User selects "Cracked Glass"
  ?
  Another SwitchNode routes based on issue type
  ?
  Eventually reach completion or action node
```

---

## Real Example: Complete Flow

See the complete flow in `WINDOW_SUPPORT_GUIDED_FLOW_EXAMPLE.json`

The flow structure:

```
START
  ?
"Welcome message" (MessageNode)
  ?
"What product?" (InputNode) ? stores in {productType}
  ?
SWITCH on {productType}
  ?? Windows ? "windows-path-message"
  ?   ?
  ?   "What's your window issue?" (InputNode) ? stores in {windowIssue}
  ?   ?
  ?   SWITCH on {windowIssue}
  ?   ?? "Cracked Glass" ? Ask urgency
  ?   ?? "Water Leak" ? Ask urgency
  ?   ?? "Won't Open" ? Ask urgency
  ?   ?? "Foggy" ? Show self-service tips
  ?   ?? "Quote Request" ? Get contact info
  ?
  ?? Doors ? "doors-path-message"
  ?   ?
  ?   Get contact info
  ?
  ?? Skylights ? "skylights-path-message"
  ?   ?
  ?   Get contact info
  ?
  ?? Get Quote ? "quote-path-message"
      ?
      Get contact info
      ?
      Create service request (ActionNode)
      ?
      SUCCESS
```

---

## SwitchNode Detailed Properties

### `variableName` (required)
The variable to evaluate. This comes from a previous InputNode.

```json
{
  "variableName": "productType"  // Set by InputNode with variableName: "productType"
}
```

### `matchType` (options: exact, contains, startswith, regex)

**exact** (default)
- User input must exactly match a route key
- "Windows" ? "windows" (if caseSensitive: true)
- Best for: select fields with fixed options

```json
{
  "matchType": "exact",
  "caseSensitive": false,  // So "Windows" = "windows"
  "routes": {"Windows": "node-id"}
}
```

**contains**
- Route key must appear anywhere in user input
- Useful for freeform text input
- "I need windows and doors" contains "windows" ?

```json
{
  "matchType": "contains",
  "routes": {"windows": "windows-path"}
}
```

**startswith**
- User input must start with the route key
- Case-insensitive by default

```json
{
  "matchType": "startswith",
  "routes": {"The window": "windows-node"}
}
```

**regex**
- Route keys are treated as regex patterns
- Advanced pattern matching
- "^[Ww]indow" matches "Window", "window", "Windows", etc.

```json
{
  "matchType": "regex",
  "routes": {"^[Ww]indow": "windows-node"}
}
```

### `routes` (required)

Dictionary mapping values to node IDs.

```json
{
  "routes": {
    "Windows": "windows-path",      // If value="Windows" ? go to windows-path
    "Doors": "doors-path",          // If value="Doors" ? go to doors-path
    "Skylights": "skylights-path"   // If value="Skylights" ? go to skylights-path
  }
}
```

### `defaultNodeId`

Where to go if the value doesn't match any route.

```json
{
  "routes": { "Windows": "..." },
  "defaultNodeId": "unknown-product-error"  // Fallback for unmapped values
}
```

---

## Key Differences from Old Model

### ? OLD (Confusing Multiple Triggers)

```json
{
  "type": "fieldCollection",
  "allowEarlyCompletion": true,
  "completionTriggerFields": [
    {
      "fieldName": "productType",
      "triggerValues": ["Windows"],
      "routeTo": "windowsPath",
      "priority": 1
    },
    {
      "fieldName": "productType",
      "triggerValues": ["Doors"],
      "routeTo": "doorsPath",
      "priority": 2
    }
  ]
}
```

**Problems:**
- Unclear structure
- Mixing field collection with routing
- Priority-based evaluation confusing
- Hard to visualize
- Difficult to extend

### ? NEW (Clear Case/Switch Statement)

```json
{
  "id": "product-question",
  "type": "input",
  "prompt": "What product?",
  "fieldType": "select",
  "variableName": "productType",
  "switchNodeId": "product-router"
},
{
  "id": "product-router",
  "type": "switch",
  "variableName": "productType",
  "routes": {
    "Windows": "windows-path",
    "Doors": "doors-path"
  },
  "defaultNodeId": "unknown"
}
```

**Benefits:**
- ? Clear structure (question ? switch)
- ? Obvious routing logic
- ? Easy to understand at a glance
- ? Natural case/switch semantics
- ? Extensible (add new routes easily)
- ? Visual-friendly (can draw this easily)

---

## Node Types Overview

### 1. **MessageNode** ??
Display information to user.

```json
{
  "type": "message",
  "message": "Here's some info",
  "nextNodeId": "next-node-id"
}
```

### 2. **InputNode** ??
Ask the user a question, store their answer.

```json
{
  "type": "input",
  "prompt": "Your question?",
  "fieldType": "select|text|email|phone|date",
  "variableName": "storedVariable",
  "options": ["Option 1", "Option 2"],
  "switchNodeId": "router-node"  // Optional: route based on answer
}
```

### 3. **SwitchNode** ?? ? THE NEW ONE YOU ASKED ABOUT
Route to different nodes based on a variable value.

```json
{
  "type": "switch",
  "variableName": "productType",
  "matchType": "exact|contains|startswith|regex",
  "routes": {"value": "node-id"},
  "defaultNodeId": "fallback-node"
}
```

### 4. **ConfirmationNode** ?
Ask user to confirm (Yes/No decision).

```json
{
  "type": "confirmation",
  "message": "Are you sure?",
  "yesNodeId": "confirm-path",
  "noNodeId": "cancel-path"
}
```

### 5. **ActionNode** ?
Execute backend operation (API call, database, email).

```json
{
  "type": "action",
  "actionType": "webhook|database|email",
  "config": "{...}",
  "successNodeId": "next-on-success",
  "errorNodeId": "next-on-error"
}
```

### 6. **EndNode** ??
Terminate the flow with final message.

```json
{
  "type": "end",
  "message": "Thanks for using our flow!",
  "exitStatus": "success|cancelled|error"
}
```

---

## Practical Examples

### Example 1: Simple Product Selection

```json
{
  "id": "what-product",
  "type": "input",
  "prompt": "Windows, Doors, or Skylights?",
  "fieldType": "select",
  "variableName": "product",
  "options": ["Windows", "Doors", "Skylights"],
  "switchNodeId": "product-router"
},
{
  "id": "product-router",
  "type": "switch",
  "variableName": "product",
  "routes": {
    "Windows": "windows-specialist",
    "Doors": "doors-specialist",
    "Skylights": "skylights-specialist"
  },
  "defaultNodeId": "try-again"
}
```

**Flow:**
```
Ask "What product?" ? User selects "Windows" ? Route to "windows-specialist"
```

### Example 2: Cascading Decisions

```json
{
  "id": "issue-type",
  "type": "input",
  "prompt": "What's wrong?",
  "fieldType": "select",
  "variableName": "issue",
  "options": ["Broken", "Foggy", "Leaking"],
  "switchNodeId": "issue-router"
},
{
  "id": "issue-router",
  "type": "switch",
  "variableName": "issue",
  "routes": {
    "Broken": "urgency-check",      // ? Ask urgency
    "Foggy": "self-service-tips",   // ? Show tips
    "Leaking": "emergency-confirm"  // ? Confirm emergency
  }
}
```

**Flow:**
```
Ask issue type
  ?? Broken ? Ask urgency (may route to emergency)
  ?? Foggy ? Show tips ? Ask quote or done
  ?? Leaking ? Confirm emergency ? Get contact
```

### Example 3: Freeform Text Matching

```json
{
  "id": "describe-issue",
  "type": "input",
  "prompt": "Tell me your issue",
  "fieldType": "textarea",
  "variableName": "issueDescription",
  "switchNodeId": "issue-classifier"
},
{
  "id": "issue-classifier",
  "type": "switch",
  "variableName": "issueDescription",
  "matchType": "contains",         // Keyword matching
  "routes": {
    "leak": "water-damage-path",
    "break": "replacement-path",
    "foggy": "cleaning-path"
  },
  "defaultNodeId": "ask-for-more-info"
}
```

**Logic:**
- User says "My window is leaking water"
- SwitchNode looks for "leak" in text ? FOUND
- Routes to "water-damage-path" ?

---

## How SwitchNode Evaluates

```csharp
// Pseudocode of SwitchNode evaluation logic

string userAnswer = context["productType"];  // Get the variable

// Determine if we have a match
foreach (var route in switchNode.Routes)
{
    bool isMatch = switchNode.MatchType switch
    {
        "exact" => Match(userAnswer, route.Key, switchNode.CaseSensitive),
        "contains" => userAnswer.Contains(route.Key, ignoreCase: !switchNode.CaseSensitive),
        "startswith" => userAnswer.StartsWith(route.Key, ignoreCase: !switchNode.CaseSensitive),
        "regex" => Regex.IsMatch(userAnswer, route.Key),
        _ => false
    };
    
    if (isMatch)
    {
        return route.Value;  // Return the node ID to navigate to
    }
}

// No match found
return switchNode.DefaultNodeId;  // Return default/fallback node
```

---

## Migration from Old Model to New

### Old Setup
```
FieldCollectionActionConfig
?? fields: [productType dropdown, other fields...]
?? completionTriggerFields: [Windows route, Doors route, ...]
?? Complex logic buried in completion triggers
```

### New Setup
```
InputNode: "What product?"
  ? (stores productType variable)
  ?
SwitchNode: "Route by product"
  ?? Windows route
  ?? Doors route
  ?? defaultNode
```

**Cleaner!** Visual, easy to understand, maps to code logic naturally.

---

## Why This is Better

### ? Clarity
- SwitchNode = case/switch statement
- Everyone understands this pattern
- No hidden logic in triggers

### ? Visualization
```
???????????????????
?  Ask: Product?  ? (InputNode)
? Windows|Doors   ?
???????????????????
         ?
    ????????????
    ?  Switch  ? (SwitchNode)
    ????????????
      ? ? ?
   W  D  S
   ?  ?  ?
   ?  ?  ?
```

This can be drawn in any flow diagram tool!

### ? Extensibility
Want to add "Siding"? Just add to routes:
```json
{
  "routes": {
    "Windows": "...",
    "Doors": "...",
    "Siding": "..."  // ? New!
  }
}
```

### ? Reusability
Use same SwitchNode structure for different decisions throughout your flow.

### ? Performance
Simple dictionary lookup = fast routing.

---

## Build Status

? **New DTOs created:** `GuidedFlowNodeDtos.cs`
? **Example flow provided:** `WINDOW_SUPPORT_GUIDED_FLOW_EXAMPLE.json`
? **All node types defined**
? **Ready to implement executor**

---

## Next Steps

1. ? **Node types defined** (done)
2. ? **Create GuidedFlowExecutor** (next)
   - Loads flow from JSON
   - Evaluates nodes sequentially
   - Handles SwitchNode routing
   - Manages context/variables
3. ? **Create Razor Pages UI** (after)
   - Visual flow editor
   - Node canvas
   - Testing interface
4. ? **Integration with existing agents** (final)
   - Hook into WebChatAgentExecutorV2
   - Use flow instead of field collection

---

## Summary: Yes to Your Question! ?

**Q:** Does model A have a node type for multi-answer questions where each choice follows a case statement?

**A:** YES! It's the **`SwitchNode`**. 

It works exactly like a switch/case statement:
- One InputNode collects the user's choice
- One SwitchNode evaluates it
- Routes to different paths based on the value
- Each path can have completely different logic

Perfect for: "Are you interested in Windows, Doors, Siding?" scenarios!

