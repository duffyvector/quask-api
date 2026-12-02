# Convert Your JSON: Step-by-Step

## What You Have

Your JSON structure with custom fields like:
- `keywords`
- `requiredCollectionFields`
- `enableAppointmentScheduling`
- `responseTemplate`
- `dataCollectionStrategy`

This won't work with the engine.

---

## What the Engine Expects

```json
{
  "version": "1.0",
  "name": "Agent Name",
  "paths": [
    {
      "id": "pathId",
      "name": "Path Name",
      "conditions": [...],
      "actions": [...]
    }
  ],
  "fallback": {...}
}
```

---

## Conversion Steps

### Step 1: Convert Your "appointmentScheduling" Path

**FROM (Your JSON):**
```json
{
  "appointmentScheduling": {
    "enabled": true,
    "priority": 1,
    "keywords": ["schedule", "appointment", "book"],
    "requiredCollectionFields": [
      {
        "fieldName": "customerName",
        "prompt": "What is your full name?",
        "dataType": "string"
      },
      ...
    ]
  }
}
```

**TO (Correct Format):**
```json
{
  "id": "appointmentScheduling",
  "name": "Appointment Scheduling",
  "conditions": [
    {
      "type": "in",
      "target": "userInputLower",
      "value": "[\"schedule\", \"appointment\", \"book\", \"reserve\", \"meeting\", \"consultation\"]"
    }
  ],
  "actions": [
    {
      "type": "fieldCollection",
      "config": "{...field collection config...}"
    }
  ]
}
```

---

## Field Mapping Guide

### Conditions (from keywords)

**What you had:**
```json
"keywords": ["schedule", "appointment", "book"]
```

**Convert to:**
```json
"conditions": [
  {
    "type": "in",
    "target": "userInputLower",
    "value": "[\"schedule\", \"appointment\", \"book\", \"reserve\", \"meeting\", \"consultation\", \"visit\", \"available\", \"calendar\", \"when can\"]"
  }
]
```

**Rules:**
- Type: `"in"` means "check if any of these values are contained in the target"
- Target: `"userInputLower"` means the user input in lowercase
- Value: Must be a **JSON array as a STRING** (not a native array)

---

### Actions (from requiredCollectionFields)

**What you had:**
```json
"requiredCollectionFields": [
  {
    "fieldName": "customerName",
    "displayName": "Full Name",
    "prompt": "What is your full name?",
    "dataType": "string",
    "validation": {
      "required": true,
      "minLength": 2
    }
  }
]
```

**Becomes part of field collection config:**
```json
"actions": [
  {
    "type": "fieldCollection",
    "config": "{\"collectionMode\": \"progressive\", \"initialMessage\": \"...\", \"fields\": \"[{\\\"fieldName\\\": \\\"customerName\\\", \\\"displayName\\\": \\\"Full Name\\\", \\\"prompt\\\": \\\"What is your full name?\\\", \\\"dataType\\\": \\\"string\\\", \\\"required\\\": true, \\\"validation\\\": \\\"{\\\\\\\"minLength\\\\\\\": 2}\\\",...}]\", \"storageKey\": \"AppointmentAttributes\", \"completionMessage\": \"...\"}"
  }
]
```

**Key transformation:**
- Entire `requiredCollectionFields` array ? `fields` property in config
- Entire config must be a **JSON-serialized STRING**

---

## Complete Conversion Example

### BEFORE (Your Format) ?

```json
{
  "agentType": "WebChat",
  "enableAppointmentScheduling": true,
  "paths": {
    "appointmentScheduling": {
      "enabled": true,
      "priority": 1,
      "keywords": ["schedule", "appointment", "book", "reserve"],
      "requiredCollectionFields": [
        {
          "fieldName": "customerName",
          "displayName": "Full Name",
          "prompt": "What is your full name?",
          "dataType": "string",
          "validation": {"required": true, "minLength": 2}
        },
        {
          "fieldName": "customerEmail",
          "displayName": "Email",
          "prompt": "What is your email?",
          "dataType": "email"
        }
      ]
    },
    "productInquiry": {
      "enabled": true,
      "priority": 2,
      "keywords": ["product", "window", "price"]
    }
  }
}
```

### AFTER (Correct Format) ?

```json
{
  "version": "1.0",
  "name": "My Agent",
  "settings": {
    "maxContextChunks": 5,
    "similarityThreshold": 0.6,
    "temperature": 0.8,
    "maxTokens": 2048
  },
  "paths": [
    {
      "id": "appointmentScheduling",
      "name": "Appointment Scheduling",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": "[\"schedule\", \"appointment\", \"book\", \"reserve\", \"meeting\", \"consultation\"]"
        }
      ],
      "actions": [
        {
          "type": "fieldCollection",
          "config": "{\"collectionMode\": \"progressive\", \"initialMessage\": \"I'd like to help schedule your appointment!\", \"fields\": \"[{\\\"fieldName\\\": \\\"customerName\\\", \\\"displayName\\\": \\\"Full Name\\\", \\\"prompt\\\": \\\"What is your full name?\\\", \\\"dataType\\\": \\\"string\\\", \\\"required\\\": true, \\\"validation\\\": \\\"{\\\\\\\"minLength\\\\\\\": 2}\\\", \\\"order\\\": 1}, {\\\"fieldName\\\": \\\"customerEmail\\\", \\\"displayName\\\": \\\"Email\\\", \\\"prompt\\\": \\\"What is your email?\\\", \\\"dataType\\\": \\\"email\\\", \\\"required\\\": true, \\\"order\\\": 2}]\", \"storageKey\": \"AppointmentAttributes\", \"completionMessage\": \"Thank you! Your appointment is scheduled.\"}"
        }
      ]
    },
    {
      "id": "productInquiry",
      "name": "Product Inquiry",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": "[\"product\", \"window\", \"door\", \"price\", \"cost\", \"how much\"]"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": "{\"query\": \"{userInput}\", \"topK\": 5}"
        }
      ]
    }
  ],
  "fallback": {
    "id": "fallback",
    "name": "Fallback",
    "conditions": [],
    "actions": [
      {
        "type": "rag",
        "config": "{\"query\": \"{userInput}\", \"topK\": 3}"
      }
    ]
  }
}
```

---

## Key Rules

1. **Paths must be an ARRAY**, not an object
   ```json
   ? "paths": { "path1": {...}, "path2": {...} }
   ? "paths": [ {"id": "path1", ...}, {"id": "path2", ...} ]
   ```
   
   OR if you want object format, custom converter handles it (but array is clearer)

2. **Conditions must exist** (even if empty to always match)
   ```json
   ? "conditions": []  // Always matches
   ? "conditions": [...]  // Match based on these
   ```

3. **Actions must exist** (at minimum one)
   ```json
   ? "actions": [{"type": "fieldCollection", "config": "..."}]
   ```

4. **Config values are JSON STRINGS**
   ```json
   ? "config": { "fields": [...] }
   ? "config": "{\"fields\": \"[...]\"}"
   ```

5. **Nested JSON must be escaped**
   ```
   String: "hello"
   JSON String: "\"hello\""
   Nested Array: "[\"item1\", \"item2\"]"
   Nested Object: "{\"key\": \"value\"}"
   Deeply Nested: "{\"key\": \"[\\\"a\\\", \\\"b\\\"]\"}"
   ```

---

## Easiest Approach

Rather than converting manually, **use the production-ready JSON**:

Location: `src/vectorapp.Web.Host/wwwroot/app/samples/agent-configuration-production-ready.json`

1. Download it
2. Paste into your Dataset's `AgentLogic` field
3. Test
4. Customize keywords as needed

This guarantees the format is correct!

---

## Troubleshooting

### Issue: Appointment path still not triggering

**Check:**
1. Does your JSON have `paths` as an array? `[ ... ]`
2. Does appointment path have `conditions`? `[{ "type": "in", ... }]`
3. Does condition have `value` as a STRING? `"value": "[\"schedule\", ...]"`
4. Does path have `actions`? `[{ "type": "fieldCollection", ... }]`
5. Is "schedule" in your keywords list?

### Issue: Field collection not starting

**Check:**
1. Is action `type` set to `"fieldCollection"`?
2. Does config have `fields` property?
3. Are fields properly escaped in config string?
4. Is `storageKey` set (e.g., "AppointmentAttributes")?

---

## Quick Test

After conversion, say:
```
"I want to schedule an appointment"
```

You should get:
```
"I'd like to help schedule your appointment!

What is your full name?"
```

If you get a generic RAG response instead, your JSON format is still wrong.

