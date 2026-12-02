# Validator Node for Guided Flow - Complete Package

## ?? Documentation Index

### For Getting Started Quickly
1. **`GUIDEDFLOW_VALIDATOR_NODE_QUICK_REFERENCE.md`** ? START HERE
   - 3-step quick start
   - Common templates
   - Use cases
   - Debugging tips

### For Deep Understanding
2. **`GUIDEDFLOW_VALIDATOR_NODE_OVERVIEW.md`**
   - Problem it solves
   - All 5 validation strategies
   - Flow diagrams
   - Best practices
   - Future roadmap

### For Implementation Details
3. **`VALIDATOR_NODE_IMPLEMENTATION_SUMMARY.md`**
   - What was added
   - Architecture
   - Code examples
   - Testing checklist

### For Ready-to-Use Examples
4. **`VALIDATOR_NODE_EXAMPLE.json`** (in `/src/vectorapp.Application/Configuration/Agents/`)
   - Complete window support flow
   - Postal code validator (allowedValues strategy)
   - Phone number validator (regex strategy)
   - Input normalization example

---

## ?? Quick Navigation

### I want to...

**...understand what this does**
? Read: `VALIDATOR_NODE_IMPLEMENTATION_SUMMARY.md` (Problem & Solution section)

**...add a validator to my flow**
? Read: `GUIDEDFLOW_VALIDATOR_NODE_QUICK_REFERENCE.md` (Use Cases section)

**...validate postal codes**
? Read: `VALIDATOR_NODE_EXAMPLE.json` or Quick Ref (Use Case 1)

**...validate phone numbers**
? Read: `VALIDATOR_NODE_EXAMPLE.json` or Quick Ref (Use Case 2)

**...understand all validation strategies**
? Read: `GUIDEDFLOW_VALIDATOR_NODE_OVERVIEW.md` (Validation Strategies section)

**...see how retries work**
? Read: `GUIDEDFLOW_VALIDATOR_NODE_OVERVIEW.md` (Flow Diagram section)

**...debug a validation issue**
? Read: `GUIDEDFLOW_VALIDATOR_NODE_QUICK_REFERENCE.md` (Debugging section)

**...see the code**
? Check:
  - DTO: `src/vectorapp.Application.Shared/Configuration/Dtos/GuidedFlowNodeDtos.cs`
  - Logic: `src/vectorapp.Application/Configuration/Agents/GuidedFlowTopicHandler.cs`

---

## ?? Getting Started in 5 Minutes

### Step 1: Understand the Concept (1 min)
**Validator Node = "Check if user input is correct"**

Example: User enters "postal code" ? Validator checks it's in our service area ? Route to next step or ask again

### Step 2: Choose a Strategy (1 min)
- **allowedValues** ? Use this for postal codes, counties (predefined list)
- **regex** ? Use this for phone, email, format validation
- Function, RAG, Custom ? Coming in Phase 2

### Step 3: Create Input + Validator Nodes (2 min)
```json
{
  "postal-input": {
    "type": "input",
    "prompt": "What's your postal code?",
    "variableName": "postalCode",
    "nextNodeId": "postal-validator"
  },
  "postal-validator": {
    "type": "validator",
    "variableName": "postalCode",
    "validationStrategy": "allowedValues",
    "strategyConfig": "{\"values\": [\"12345\", \"23456\"]}",
    "successNodeId": "next-question",
    "errorNodeId": "no-service"
  }
}
```

### Step 4: Deploy and Test (1 min)
- Upload flow JSON
- Try entering a valid postal code ? should proceed
- Try entering invalid ? should retry up to 3 times
- Try entering invalid 3+ times ? route to error node

---

## ?? At a Glance

| Feature | Status | Details |
|---------|--------|---------|
| **allowedValues strategy** | ? Ready | Check against predefined list |
| **regex strategy** | ? Ready | Pattern matching, format validation |
| **Retry management** | ? Ready | Auto-track retries, show help msgs |
| **Input normalization** | ? Ready | uppercase, lowercase, trim, format |
| **Error handling** | ? Ready | Multiple error messages, routing |
| **Variable storage** | ? Ready | Result + error details |
| **function strategy** | ?? Phase 2+ | Database/API validation |
| **RAG strategy** | ?? Phase 2+ | LLM interpretation |
| **custom strategy** | ?? Phase 2+ | Complex logic |

---

## ?? Code Structure

### Modified Files
```
src/vectorapp.Application.Shared/
  ?? Configuration/Dtos/
     ?? GuidedFlowNodeDtos.cs ? Added ValidatorNodeDto class

src/vectorapp.Application/
  ?? Configuration/Agents/
     ?? GuidedFlowTopicHandler.cs ? Added validation logic
```

### New Documentation
```
GUIDEDFLOW_VALIDATOR_NODE_QUICK_REFERENCE.md ? START HERE
GUIDEDFLOW_VALIDATOR_NODE_OVERVIEW.md
VALIDATOR_NODE_IMPLEMENTATION_SUMMARY.md
VALIDATOR_NODE_INDEX.md (this file)

src/vectorapp.Application/Configuration/Agents/
  ?? VALIDATOR_NODE_EXAMPLE.json ? Working example flow
```

---

## ?? How It Works (High Level)

```
1. User provides input
   ?
2. Input node stores it in variable
   ?
3. Validator node evaluates it
   ?? Valid? ? Continue to success path
   ?? Invalid? ? Increment retry counter
         ?? Retry < max? ? Show error + hint ? Ask again (back to step 1)
         ?? Retry = max? ? Route to error handler
```

---

## ?? Real-World Example: Window Support Flow

**Scenario:** Collect postal code before proceeding

**User Journey:**
```
Bot: "What's your postal code?"
User: "99999"
?
(Validator checks: "99999" not in allowed list)
?
Bot: "Sorry, postal code '99999' is not in our service area. 
     We serve: 01001, 02101, 03101, 04101"
User: "Oh, I meant 01001"
?
(Validator checks: "01001" IS in allowed list)
?
Bot: "Great! Let's continue..."
```

---

## ?? Use Cases

### ? Currently Supported
- **Postal codes** ? allowedValues strategy
- **Phone numbers** ? regex strategy
- **Product codes/SKUs** ? regex strategy
- **Email formats** ? regex strategy
- **Fixed selections** ? allowedValues strategy
- **Any format validation** ? regex strategy

### ?? Coming in Phase 2+
- Postal code ? County mapping via API
- Phone validation via telecom API
- Inventory checks
- Real-time availability
- Natural language variations ("same-day" ? "Emergency")

---

## ? FAQ

**Q: How many retries?**
A: 3 by default, configurable via `maxRetries`

**Q: Can I use regular expressions?**
A: Yes! Use `regex` strategy with standard .NET regex syntax

**Q: What happens if validation fails 3 times?**
A: Routes to `errorNodeId` with optional message

**Q: Can I transform the input?**
A: Yes! Use `normalizeOnSuccess` to uppercase/format/trim

**Q: When is it ready? (Function/RAG strategies)**
A: Phase 2+ (future), but allowedValues & regex ready now

**Q: Backward compatible?**
A: Yes! Existing flows without validators work unchanged

**Q: How do I access validation results?**
A: Use `resultVariableName` and `errorDetailVariableName`

---

## ?? Next Steps

1. **Read:** `GUIDEDFLOW_VALIDATOR_NODE_QUICK_REFERENCE.md`
2. **Study:** `VALIDATOR_NODE_EXAMPLE.json` in your workspace
3. **Try:** Add a validator to an existing flow
4. **Build:** Deploy and test with real users
5. **Feedback:** Report issues or enhancement requests

---

## ?? Questions?

### General Questions
? See `GUIDEDFLOW_VALIDATOR_NODE_OVERVIEW.md` (FAQ section)

### "How do I...?" Questions
? See `GUIDEDFLOW_VALIDATOR_NODE_QUICK_REFERENCE.md` (Common Use Cases)

### Technical Questions
? See `VALIDATOR_NODE_IMPLEMENTATION_SUMMARY.md` (Code Examples)

### Debugging
? See `GUIDEDFLOW_VALIDATOR_NODE_QUICK_REFERENCE.md` (Debugging section)

---

## ?? Summary

You now have a **production-ready Validator Node** that:
- ? Validates user input using multiple strategies
- ? Automatically manages retries (up to configurable limit)
- ? Shows helpful error messages and hints
- ? Normalizes/formats input if needed
- ? Stores validation results for downstream use
- ? Gracefully handles errors
- ? Works in chains for complex validation flows

**Start with:** `GUIDEDFLOW_VALIDATOR_NODE_QUICK_REFERENCE.md`

**Work with:** `VALIDATOR_NODE_EXAMPLE.json` in your workspace

**Deep dive:** `GUIDEDFLOW_VALIDATOR_NODE_OVERVIEW.md`

---

## ?? Validation Strategy Quick Lookup

| Need to... | Use Strategy | Status |
|-----------|-------------|--------|
| Check if value is in a list | allowedValues | ? Ready |
| Validate phone format | regex | ? Ready |
| Validate postal code format | regex | ? Ready |
| Validate email format | regex | ? Ready |
| Check against database | function | ?? Soon |
| Handle user abbreviations | rag | ?? Soon |
| Custom multi-step logic | custom | ?? Soon |

---

**Happy validating! ??**
