# ? START HERE: Why Your Appointment Path Isn't Working

## TL;DR

**Your JSON structure is completely wrong.** The engine doesn't read `keywords` or `requiredCollectionFields`. It reads `conditions` and `actions`.

---

## The Problem In 30 Seconds

### What You Have (DOESN'T WORK ?)

```json
{
  "paths": {
    "appointmentScheduling": {
      "keywords": ["schedule", "appointment"],
      "requiredCollectionFields": [...]
    }
  }
}
```

### What You Need (WORKS ?)

```json
{
  "paths": [
    {
      "id": "appointmentScheduling",
      "conditions": [
        {"type": "in", "target": "userInputLower", "value": "[\"schedule\", \"appointment\"]"}
      ],
      "actions": [
        {"type": "fieldCollection", "config": "{...}"}
      ]
    }
  ]
}
```

---

## How Prompt Evaluation Works

### Answer to Your Question

> Does it convert to Vector/Intent or evaluate text for keywords?

**ANSWER: Text-based keyword matching (NO VECTORS, NO ML)**

```
User input: "I want to schedule an appointment"
    ?
Lowercase: "i want to schedule an appointment"
    ?
Check each path's conditions:
  - Is "schedule" in the input? YES ?
  - Route to appointment path
    ?
Execute appointment action:
  - type: "fieldCollection"
  - Show: "What is your full name?"
```

**That's it. No vectors. No intent extraction. Just string matching.**

---

## Why It's Not Working

### Flow With Your Current JSON

```
1. Engine reads your path.Conditions
   Result: NULL/Empty ? (You don't have this field!)
   
2. Engine reads your path.Actions  
   Result: NULL/Empty ? (You don't have this field!)
   
3. Engine looks at path.keywords
   Result: Not used ? (Engine doesn't check this field!)
   
4. Falls back to RAG
   Returns: Generic response ?
```

### Flow With Correct JSON

```
1. Engine reads your path.Conditions
   Result: [{"type": "in", "target": "userInputLower", "value": "[\"schedule\", \"appointment\"]"}] ?
   
2. Check condition: Does input contain "schedule"?
   Result: YES ?
   
3. Engine reads path.Actions
   Result: [{"type": "fieldCollection", "config": "..."}] ?
   
4. Execute fieldCollection action
   Returns: "What is your full name?" ?
```

---

## Field Mapping Quick Reference

```
YOUR FIELD                      GOES TO
????????????????????????????????????????????????????????????
keywords                    ?   conditions[0].value
enabled                     ?   (path is enabled by default)
requiredCollectionFields    ?   actions[0].config.fields
systemPrompt                ?   (store in separate context)
responseTemplate            ?   actions[0].config.completionMessage
```

---

## Solution: 3 Steps

### Step 1: Get Correct JSON

File: `src/vectorapp.Web.Host/wwwroot/app/samples/agent-configuration-production-ready.json`

Or see: `CONVERT_YOUR_JSON_STEP_BY_STEP.md`

### Step 2: Paste Into Dataset

1. Go to your Dataset configuration
2. Find "AgentLogic" field
3. Paste the correct JSON
4. Save

### Step 3: Test

Say: `"I want to schedule an appointment"`

Expected: `"What is your full name?"`

If you get a RAG response: JSON format is still wrong

---

## Document Guide

| Document | Read If... |
|----------|-----------|
| **This File** | You want a quick fix |
| `PROMPT_EVALUATION_EXPLAINED.md` | You want to understand how it works |
| `YOUR_JSON_IS_INCOMPATIBLE_HERE_IS_WHY.md` | You want detailed explanation |
| `JSON_STRUCTURE_COMPARISON.md` | You want side-by-side comparison |
| `CONVERT_YOUR_JSON_STEP_BY_STEP.md` | You want step-by-step conversion |

---

## The Real Issue

Your JSON has a completely different structure than what the `WebChatLogicEngine` expects.

**You designed:**
```
keywords + requiredCollectionFields + systemPrompt
```

**Engine expects:**
```
conditions + actions
```

These are incompatible. **You need to use engine's format.**

---

## What To Do Right Now

1. ? Open: `src/vectorapp.Web.Host/wwwroot/app/samples/agent-configuration-production-ready.json`
2. ? Copy entire JSON
3. ? Paste into your Dataset.AgentLogic field
4. ? Save
5. ? Test

Done. Should work.

---

## Why Production-Ready JSON Works

```json
{
  "version": "1.0",
  "name": "Window World Multi-Path Agent",
  "paths": [
    {
      "id": "appointmentScheduling",
      "name": "Appointment Scheduling",
      "conditions": [           ? ? Engine reads this
        {
          "type": "in",
          "target": "userInputLower",
          "value": "[\"schedule\", \"appointment\", \"book\", ...]"
        }
      ],
      "actions": [              ? ? Engine reads this
        {
          "type": "fieldCollection",
          "config": "{...field collection config...}"
        }
      ]
    }
  ]
}
```

---

## Common Mistakes to Avoid

? Paths as object: `"paths": { "path1": {...} }`  
? Paths as array: `"paths": [ { "id": "path1", ... } ]`

? No conditions: `"id": "path1"` (missing conditions field)  
? With conditions: `"id": "path1", "conditions": [...]`

? No actions: `"conditions": [...]` (missing actions field)  
? With actions: `"conditions": [...], "actions": [...]`

? Config as object: `"config": { "fields": [...] }`  
? Config as string: `"config": "{\"fields\": \"[...]\"}"`

---

## Questions?

**Q: Does it use vectors or ML?**  
A: No. Just text matching.

**Q: Where's my keywords field?**  
A: Becomes `conditions[0].value` (as a JSON array string)

**Q: Where's my requiredCollectionFields?**  
A: Becomes `actions[0].config.fields` (nested JSON string)

**Q: Why is my JSON incompatible?**  
A: Different structure than engine expects.

**Q: Will my JSON ever work?**  
A: Only if you rewrite it to match the expected format.

**Q: Can I modify the engine to use my format?**  
A: Not recommended. Use the standard format instead.

---

## Next Steps

1. **Copy production-ready JSON** (5 seconds)
2. **Paste into Dataset** (10 seconds)
3. **Test** (30 seconds)
4. **Done** ?

Total time: Less than 1 minute.

