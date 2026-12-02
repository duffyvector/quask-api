# SwitchNode: Quick Reference Card

## ? YES to Your Question!

> "Multi-answer question where each choice follows a path?"

**Answer:** The **`SwitchNode`** - it's a case/switch statement.

---

## The Pattern

```
???????????????????????
?  InputNode          ?
?  "What product?"    ?
?  Windows|Doors|...  ?
???????????????????????
         ? stores answer in variable
         ?
???????????????????????
?  SwitchNode         ?
?  Evaluate variable  ?
?  Match answer       ?
???????????????????????
  ?      ?     ?
  ?      ?     ?
 Win    Door  Sky
 Path   Path  Path
```

---

## JSON Syntax

### InputNode: Collect Answer
```json
{
  "id": "ask-product",
  "type": "input",
  "prompt": "What product?",
  "fieldType": "select",
  "variableName": "productType",
  "options": ["Windows", "Doors", "Skylights"],
  "switchNodeId": "product-router"
}
```

### SwitchNode: Route Based on Answer
```json
{
  "id": "product-router",
  "type": "switch",
  "variableName": "productType",
  "routes": {
    "Windows": "windows-node",
    "Doors": "doors-node",
    "Skylights": "skylights-node"
  },
  "defaultNodeId": "error-node"
}
```

---

## How It Evaluates

```csharp
// Get the variable value
string productType = context["productType"];  // = "Windows"

// Check each route
foreach (var route in switchNode.routes)
{
    if (route.key == productType)  // "Windows" == "Windows" ?
    {
        return route.value;  // "windows-node"
    }
}

// No match: return default
return switchNode.defaultNodeId;
```

---

## Match Types

| Type | Example | Use Case |
|------|---------|----------|
| `exact` | "Windows" == "Windows" | Select fields |
| `contains` | "windows" in "I need windows and doors" | Free text |
| `startswith` | text.StartsWith("win") | Prefix matching |
| `regex` | `^[Ww]indow` | Complex patterns |

---

## All Node Types

| Node | Purpose | Example |
|------|---------|---------|
| **Message** | Show info | "Welcome!" ? nextNode |
| **Input** | Ask question | "What product?" ? store in variable |
| **Switch** ? | Route by value | variableName ? { key: node } |
| **Confirmation** | Get approval | "Sure?" ? yesNode or noNode |
| **Action** | Execute API | ? successNode or errorNode |
| **End** | Finish flow | "Goodbye!" |

---

## Real Example: Product Selection

```json
{
  "id": "window-support",
  "name": "Window Support",
  "entryNodeId": "welcome",
  "nodes": {
    "welcome": {
      "type": "message",
      "message": "Welcome!",
      "nextNodeId": "ask-product"
    },
    "ask-product": {
      "type": "input",
      "prompt": "Windows, Doors, or Skylights?",
      "fieldType": "select",
      "variableName": "product",
      "options": ["Windows", "Doors", "Skylights"],
      "switchNodeId": "product-router"
    },
    "product-router": {
      "type": "switch",
      "variableName": "product",
      "routes": {
        "Windows": "windows-info",
        "Doors": "doors-info",
        "Skylights": "skylights-info"
      },
      "defaultNodeId": "try-again"
    },
    "windows-info": {
      "type": "message",
      "message": "Windows specialist here!",
      "nextNodeId": "get-contact"
    },
    "doors-info": {
      "type": "message",
      "message": "Doors specialist here!",
      "nextNodeId": "get-contact"
    },
    "skylights-info": {
      "type": "message",
      "message": "Skylights specialist here!",
      "nextNodeId": "get-contact"
    },
    "get-contact": {
      "type": "input",
      "prompt": "Your phone?",
      "fieldType": "phone",
      "variableName": "phone",
      "nextNodeId": "submit"
    },
    "submit": {
      "type": "action",
      "actionType": "webhook",
      "config": "{\"url\": \"/api/submit\"}",
      "successNodeId": "done",
      "errorNodeId": "error"
    },
    "done": {
      "type": "end",
      "message": "? Done! We'll call you."
    },
    "error": {
      "type": "end",
      "message": "? Error. Try again later.",
      "exitStatus": "error"
    },
    "try-again": {
      "type": "message",
      "message": "Sorry, didn't understand. Try again.",
      "nextNodeId": "ask-product"
    }
  }
}
```

---

## Flow Walkthrough

```
User                          Flow
????????????????????????????????????????????
                         [welcome]
                         "Welcome!"
                             ?
Sees welcome msg          [ask-product]
                          Input node
                          ?
User: "Windows"           Stores: product="Windows"
                             ?
                         [product-router]
                         Switch node
                         Check: product="Windows"
                             ?
                         Routes to: windows-info
                             ?
Sees "Windows             [windows-info]
specialist here!"         Message node
                             ?
                         [get-contact]
                         Input node
                         ?
User: "(555) 123-4567"    Stores: phone="(555)123-4567"
                             ?
                         [submit]
                         Action node
                         Call API
                             ?
API success               [done]
                         End node
                             ?
Sees "Done! We'll         COMPLETE ?
call you"
```

---

## Why This is Better

```
OLD WAY:
????????????????????????????????
FieldCollectionActionConfig
?? fields: [productType]
?? completionTriggerFields:
   ?? Windows ? route
   ?? Doors ? route
   ?? Skylights ? route
CONFUSING! ??


NEW WAY:
????????????????????????????????
InputNode: "What product?"
   ?
SwitchNode: Route by answer
   ?? Windows ? node
   ?? Doors ? node
   ?? Skylights ? node
CLEAR! ?
```

---

## Copy-Paste Template

```json
{
  "id": "your-flow",
  "name": "Your Flow Name",
  "entryNodeId": "start",
  "nodes": {
    "start": {
      "type": "message",
      "message": "Welcome!",
      "nextNodeId": "ask-question"
    },
    "ask-question": {
      "type": "input",
      "prompt": "Choose one:",
      "fieldType": "select",
      "variableName": "choice",
      "options": ["Option A", "Option B", "Option C"],
      "switchNodeId": "router"
    },
    "router": {
      "type": "switch",
      "variableName": "choice",
      "routes": {
        "Option A": "path-a",
        "Option B": "path-b",
        "Option C": "path-c"
      },
      "defaultNodeId": "error"
    },
    "path-a": {
      "type": "message",
      "message": "You chose A!",
      "nextNodeId": "end"
    },
    "path-b": {
      "type": "message",
      "message": "You chose B!",
      "nextNodeId": "end"
    },
    "path-c": {
      "type": "message",
      "message": "You chose C!",
      "nextNodeId": "end"
    },
    "end": {
      "type": "end",
      "message": "Thanks!"
    },
    "error": {
      "type": "end",
      "message": "Error!",
      "exitStatus": "error"
    }
  }
}
```

---

## SwitchNode Properties

```
variableName         ? Which variable to check?
matchType            ? How to match? (exact|contains|startswith|regex)
caseSensitive        ? Case sensitive? (true|false)
routes               ? Dictionary of value ? nodeId
defaultNodeId        ? Fallback node if no match
```

---

## Implementation Status

? Node types defined  
? Example flows provided  
? Documentation complete  
? Build successful  

? Next: Build GuidedFlowExecutor to make it work

---

## Key Point

The **SwitchNode** is your answer to:

> "If user selects Windows/Doors/Skylights, each follows a different path"

It's a case/switch statement in JSON format!

```
case "Windows": goto windows-path;
case "Doors": goto doors-path;
case "Skylights": goto skylights-path;
default: goto error-path;
```

Simple, clear, powerful! ?

---

See full documentation in:
- `GUIDED_FLOW_NODE_ARCHITECTURE_EXPLAINED.md`
- `SWITCH_NODE_VISUAL_GUIDE.md`
- `NODE_BASED_GUIDEDFLOW_IMPLEMENTATION_SUMMARY.md`

