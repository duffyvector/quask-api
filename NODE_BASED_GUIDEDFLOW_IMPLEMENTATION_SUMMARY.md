# Node-Based GuidedFlow Architecture - Implementation Summary

## ? What We've Built

A complete **Phase 1 Node-Based GuidedFlow system** (Option A) designed for your .NET 9 Razor Pages application.

---

## ?? Deliverables

### 1. **Node Type Definitions** ?
**File:** `src/vectorapp.Application.Shared/Configuration/Dtos/GuidedFlowNodeDtos.cs`

Six core node types:

1. **MessageNode** - Display information
2. **InputNode** - Collect user input  
3. **SwitchNode** ? - Route based on previous answer (YOUR ANSWER!)
4. **ConfirmationNode** - Ask for approval
5. **ActionNode** - Execute backend operation
6. **EndNode** - Terminate flow

### 2. **Complete Example Flow** ?
**File:** `src/vectorapp.Application/Configuration/Agents/WINDOW_SUPPORT_GUIDED_FLOW_EXAMPLE.json`

Real-world window support flow showing:
- Product selection with SwitchNode
- Cascading decisions
- Issue categorization
- Urgency handling
- Confirmation gates
- Action execution

### 3. **Comprehensive Documentation** ?

| Document | Purpose |
|----------|---------|
| `GUIDED_FLOW_NODE_ARCHITECTURE_EXPLAINED.md` | Complete architecture guide |
| `SWITCH_NODE_VISUAL_GUIDE.md` | Visual flow diagrams & examples |
| This file | Implementation summary |

---

## ?? Your Specific Question: Answered!

### ? Question
> "Does this model A have a node type for asking multi-answer question, so that the choice follows a case statement? So that if a user answers a question that are you interested in Windows, Doors, Siding, etc, each answer follows a path?"

### ? Answer
**YES!** The **`SwitchNode`** is exactly what you're asking for.

### ?? How It Works

```
User Flow:
1. InputNode asks: "What product? Windows|Doors|Skylights|Siding"
   ?? User selects "Windows"
   ?? Value stored in {productType} variable

2. SwitchNode evaluates:
   ?? Check {productType} variable
   ?? Match against routes
   ?? "Windows" found in routes!
   
3. SwitchNode routes:
   ?? productType="Windows" ? route to "windows-path-message"
   ?? productType="Doors" ? route to "doors-path-message"
   ?? productType="Skylights" ? route to "skylights-path-message"
   ?? (anything else) ? route to "default-node"

4. Each path continues independently:
   ?? Windows path ? ask about window issues ? route by issue type
   ?? Doors path ? ask about door needs ? get contact info
   ?? etc.
```

### ?? JSON Example

```json
{
  "id": "product-question",
  "type": "input",
  "prompt": "What are you interested in?",
  "fieldType": "select",
  "variableName": "productType",
  "options": ["Windows", "Doors", "Skylights", "Siding"],
  "switchNodeId": "product-router"
}

// This InputNode stores user's choice in {productType}
// Then routes to SwitchNode

{
  "id": "product-router",
  "type": "switch",
  "variableName": "productType",
  "routes": {
    "Windows": "windows-path",
    "Doors": "doors-path",
    "Skylights": "skylights-path",
    "Siding": "siding-path"
  },
  "defaultNodeId": "unknown-product"
}

// SwitchNode evaluates productType and routes accordingly
```

---

## ??? Architecture Overview

### Node Types & Their Relationships

```
????????????????????????????????????????
?   GuidedFlowDefinitionDto            ?
????????????????????????????????????????
? - id: string                         ?
? - nodes: Dict<string, NodeDto>       ?
? - entryNodeId: string                ?
? - settings: GuidedFlowSettingsDto    ?
????????????????????????????????????????
           ?
           ? contains many
           ?
    ???????????????????????????????????
    ?  GuidedFlowNodeDto (abstract)   ?
    ??????????????????????????????????
    ? - id: string                   ?
    ? - type: string                 ?
    ? - name: string                 ?
    ??????????????????????????????????
           ?
           ? inherited by
      ???????????????????????????????????????
      ?         ?      ?      ?      ?      ?
   Message   Input  Switch Confirm Action  End
   Node      Node   Node    Node    Node   Node
```

### Data Flow

```
Flow Definition (JSON)
     ?
Parse into GuidedFlowDefinitionDto
     ?
Create GuidedFlowExecutionContextDto
     ?
Start at entryNodeId
     ?
Execute current node:
  ?? MessageNode: Show message ? go to nextNodeId
  ?? InputNode: Show prompt ? await user input ? store in variable
  ?   ?? If switchNodeId set, route to SwitchNode
  ?? SwitchNode: Evaluate variable ? find matching route ? go to that node ?
  ?? ConfirmationNode: Show question ? await Yes/No ? go to yesNodeId or noNodeId
  ?? ActionNode: Execute action ? go to successNodeId or errorNodeId
  ?? EndNode: Show final message ? flow complete
     ?
Update execution context
     ?
Repeat until EndNode reached
```

---

## ?? Comparison: Old vs New

### ? OLD MODEL (Field Collection with Completion Triggers)

```
FieldCollectionActionConfigDto
?? fields: FieldDefinitionDto[]
?  ?? productType: FieldDefinitionDto
?? completionTriggerFields: CompletionTriggerFieldDto[]
?  ?? productType="Windows" ? windowsPath
?  ?? productType="Doors" ? doorsPath
?  ?? productType="Skylights" ? skylightsPath
?? Complex nested logic

Problems:
? Mixing input collection with routing logic
? Unclear structure (triggers not obvious)
? Priority-based instead of route-based
? Hard to visualize
? Difficult to extend
? Nested path complexity
```

### ? NEW MODEL (Node-Based)

```
GuidedFlowDefinitionDto
?? nodes:
?  ?? product-question (InputNode)
?  ?  ?? switchNodeId: "product-router"
?  ?? product-router (SwitchNode)
?     ?? Windows ? windows-path
?     ?? Doors ? doors-path
?     ?? Skylights ? skylights-path

Benefits:
? Clear separation of concerns
? Obvious routing logic
? Route-based decision making
? Easy to diagram visually
? Simple to extend (add new routes)
? Natural code/flowchart mapping
? Reusable node patterns
```

---

## ?? Key Features

### 1. **Type-Safe Node Hierarchy**
```csharp
public abstract class GuidedFlowNodeDto
{
    public string Id { get; set; }
    public abstract string NodeType { get; }  // "message", "input", etc.
    public string Name { get; set; }
}

// Each type implements this
public class MessageNodeDto : GuidedFlowNodeDto
{
    public override string NodeType => "message";
    public string Message { get; set; }
    public string NextNodeId { get; set; }
}
```

### 2. **SwitchNode with Multiple Match Types**

```json
{
  "type": "switch",
  "variableName": "userInput",
  "matchType": "exact|contains|startswith|regex",
  "routes": { "key": "nodeId" },
  "defaultNodeId": "fallback"
}
```

**Match Types:**
- `exact` - Exact match (case insensitive by default)
- `contains` - Keyword matching (anywhere in text)
- `startswith` - Prefix matching
- `regex` - Regular expression patterns

### 3. **State Management**

```csharp
public class GuidedFlowExecutionContextDto
{
    public string FlowId { get; set; }
    public string CurrentNodeId { get; set; }
    public Dictionary<string, object> Variables { get; set; }
    public List<string> VisitedNodes { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public bool IsComplete { get; set; }
}
```

### 4. **Placeholder Support**

Messages and prompts can use `{variableName}` placeholders:

```json
{
  "type": "message",
  "message": "Thanks {customerName}! Your {productType} request for {urgency} will be handled soon."
}
```

Becomes: "Thanks John! Your Windows request for Emergency will be handled soon."

---

## ?? Use Cases Covered

### ? Sequential Flow
```
MessageNode ? InputNode ? ActionNode ? EndNode
```

### ? Branching Flow
```
InputNode ? SwitchNode ? Multiple paths ? Converge ? ActionNode
```

### ? Cascading Decisions
```
InputNode ? Switch ? InputNode ? Switch ? InputNode ? Action
```

### ? Conditional Confirmation
```
InputNode ? ConfirmationNode ? (Yes) ? ActionNode
                             ? (No) ? RestartNode
```

### ? Error Handling
```
ActionNode ? (Success) ? NextNode
          ? (Error) ? ErrorNode ? Retry/Cancel
```

### ? Self-Service Paths
```
InputNode ? Switch ? MessageNode (tips) ? Ask quote ? Action
```

---

## ?? Migration Path from Current Model

### Step 1: Understand Current Structure
- `AgentTopicVersion.FlowDefinition` stores JSON
- Currently uses `WebChatAgentLogicDto` with paths/conditions
- `WebChatLogicEngine` evaluates paths

### Step 2: Map Old ? New
```
DecisionPathDto (old)
?? conditions
?? actions
?? nestedPaths

GuidedFlowNodeDto (new)
?? MessageNode (simple info)
?? InputNode (collect + optional switch)
?? SwitchNode (routing)
?? ActionNode (execute)
?? EndNode (complete)
```

### Step 3: Build GuidedFlowExecutor
```csharp
public class GuidedFlowExecutor : IGuidedFlowExecutor
{
    public GuidedFlowDefinitionDto Flow { get; set; }
    public GuidedFlowExecutionContextDto ExecutionContext { get; set; }
    
    public async Task InitializeAsync(string flowJson)
    public async Task ExecuteAsync(string userInput)
    public string GetCurrentNodeResponse()
    public bool IsComplete()
}
```

### Step 4: Integrate with WebChatAgentExecutorV2
```csharp
// In WebChatAgentExecutorV2
var executor = new GuidedFlowExecutor();
await executor.InitializeAsync(flow.FlowDefinition);

while (!executor.IsComplete())
{
    // Get node response
    var response = executor.GetCurrentNodeResponse();
    
    // Send to user
    await SendMessageAsync(response);
    
    // Get user input
    var input = await GetUserInputAsync();
    
    // Process
    await executor.ExecuteAsync(input);
}
```

---

## ?? Why This Architecture is Better

### ? **Clarity**
- SwitchNode = switch/case statement (everyone understands this)
- Each node has one responsibility
- Flow logic is explicit

### ? **Visualization**
- Can be drawn as flowchart/diagram
- Visual builders (like Zapier, n8n) use this model
- Natural for UI canvas representation

### ? **Extensibility**
- Add new node types without breaking existing ones
- Add new match types to SwitchNode
- Plug in custom action handlers

### ? **Testability**
- Each node type is independently testable
- Easy to mock execution context
- Clear input/output for each node

### ? **Maintainability**
- Small, focused node classes
- Easy to find/fix bugs
- Simple to understand for new developers

### ? **Performance**
- O(1) dictionary lookup for route matching
- No priority-based searching
- Lazy evaluation (only evaluate current node)

---

## ?? Files Created

| File | Purpose |
|------|---------|
| `GuidedFlowNodeDtos.cs` | Node type definitions |
| `WINDOW_SUPPORT_GUIDED_FLOW_EXAMPLE.json` | Complete working example |
| `GUIDED_FLOW_NODE_ARCHITECTURE_EXPLAINED.md` | Architecture deep dive |
| `SWITCH_NODE_VISUAL_GUIDE.md` | Visual guide & examples |
| This file | Implementation summary |

---

## ? Build Status

```
Build: ? SUCCESSFUL
Files: ? Created and valid C#
Dependencies: ? Already in codebase
.NET Version: ? 9.0 compatible
```

---

## ?? Next Steps

### Phase 2: Implement Executor (Week 1-2)
- [ ] Create `IGuidedFlowExecutor` interface
- [ ] Implement `GuidedFlowExecutor`
  - [ ] Load flow definition
  - [ ] Track execution state
  - [ ] Evaluate nodes
  - [ ] Handle SwitchNode routing
  - [ ] Manage variables
- [ ] Unit tests for each node type

### Phase 3: Razor Pages UI (Week 3-4)
- [ ] Flow editor page
- [ ] Visual canvas (node diagram)
- [ ] Node inspector
- [ ] Test flow execution

### Phase 4: Integration (Week 5)
- [ ] Hook into `WebChatAgentExecutorV2`
- [ ] Map old `FlowDefinition` to new format (or support both)
- [ ] End-to-end testing

---

## ?? Summary for Your Question

### Your Question
> "Does this model A have a node type for asking multi-answer question, so that the choice follows a case statement?"

### Direct Answer
? **YES** - The `SwitchNode` type

### How It Works
1. **InputNode** collects user's choice (Windows/Doors/Skylights)
2. **SwitchNode** evaluates the choice
3. Routes to different paths based on the answer
4. Each path has completely independent logic

### Example
```json
// User sees this:
{
  "type": "input",
  "prompt": "Windows, Doors, or Skylights?",
  "options": ["Windows", "Doors", "Skylights"]
}

// Then SwitchNode routes based on answer:
{
  "type": "switch",
  "routes": {
    "Windows": "windows-flow",
    "Doors": "doors-flow",
    "Skylights": "skylights-flow"
  }
}
```

### Status
? Complete  
? Documented  
? Examples provided  
? Ready to implement executor

---

## ?? Key Takeaway

You've designed a **proper node-based architecture** that:
- ? Is clearer than the old trigger-based system
- ? Maps naturally to visual flowchart diagrams
- ? Uses familiar programming patterns (switch/case)
- ? Is easy to extend and maintain
- ? Supports all real-world flow scenarios

This is the foundation for a **visual flow builder** that business users can understand and modify!

---

**Ready to implement the executor?** ??

