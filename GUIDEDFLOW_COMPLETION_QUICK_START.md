# GuidedFlow Completion - Quick Start (2 Minutes)

## The Problem You Identified ?

Completion message looks weird:
```
Thanks — I've finished collecting details for Topic:
    productLine: Windows
    windowStyle: Double Hung
```

## The Solution

Add these 6 fields to your fieldCollection config:

### Minimal Config (Just Customize Message)

```json
{
  "type": "fieldCollection",
  "config": {
    "initialMessage": "Let me understand your needs...",
    "fields": "[...]",
    "completionMessage": "Perfect! I've captured your preferences. We'll help you find the best solution."
  }
}
```

**Result:**
```
Perfect! I've captured your preferences. 
We'll help you find the best solution.
```

---

### Full Config (With Early Completion)

```json
{
  "type": "fieldCollection",
  "config": {
    "initialMessage": "What are your needs?",
    "fields": "[...]",
    
    // ? Completion message (NEW)
    "completionMessage": "Perfect! You selected {windowStyle}.",
    
    // ? Hide raw data (NEW) 
    "showCollectedDataInMessage": false,
    
    // ? Early completion (NEW)
    "allowEarlyCompletion": true,
    "completionTriggerField": "windowStyle",
    "earlyCompletionMessage": "Got it! Our specialist will help with your {windowStyle} needs."
  }
}
```

**Result (Early Completion):**
```
User: "I need Double Hung windows"
Bot: "Got it! Our specialist will help with your Double Hung needs."
[Collection ends - no more questions]
```

---

## 5-Minute Setup

### Step 1: Identify Your fieldCollection Config
In your Dataset ? AgentLogic field, find:
```json
"actions": [{
  "type": "fieldCollection",
  "config": { ... }
}]
```

### Step 2: Add New Fields
Add these to the `config` object:
```json
"config": {
  // ... existing fields ...
  
  "completionMessage": "Your message here",
  "showCollectedDataInMessage": false,
  "dataHeaderMessage": "Here's what I collected:",
  "allowEarlyCompletion": false,
  "completionTriggerField": "fieldName",
  "earlyCompletionMessage": "Message for early completion"
}
```

### Step 3: Save & Test
Done! ?

---

## Quick Reference

| Field | Purpose | Example |
|-------|---------|---------|
| `completionMessage` | What to show when done | `"Thanks! Your {fieldName} is noted."` |
| `showCollectedDataInMessage` | Show raw field data? | `false` (default, cleaner) |
| `dataHeaderMessage` | Header for field data | `"Here's your info:"` |
| `allowEarlyCompletion` | Can stop early? | `true` / `false` |
| `completionTriggerField` | Which field stops early? | `"windowStyle"` |
| `earlyCompletionMessage` | Message if stopped early | `"Got it! We'll help with {windowStyle}."` |

---

## Copy-Paste Examples

### Example 1: Simple Message Change
```json
{
  "completionMessage": "? All set! We have everything we need."
}
```

### Example 2: Personalized Message
```json
{
  "completionMessage": "Great, {customerName}! Your appointment for {preferredDate} at {preferredTime} is confirmed."
}
```

### Example 3: Early Exit (Product Selection)
```json
{
  "completionMessage": "Perfect! You chose {productType}.",
  "allowEarlyCompletion": true,
  "completionTriggerField": "productType",
  "earlyCompletionMessage": "Our {productType} specialist will be in touch shortly!"
}
```

### Example 4: Show Collected Data
```json
{
  "completionMessage": "Here's your selection:",
  "showCollectedDataInMessage": true,
  "dataHeaderMessage": "Please confirm this is correct:"
}
```

---

## Placeholders Available

Use `{fieldName}` in messages:
- `{customerName}` 
- `{windowStyle}`
- `{preferredDate}`
- `{productType}`
- Any field in your fields array!

---

## Before & After

### BEFORE
```
Thanks — I've finished collecting details for Topic:
    productLine: Windows
    windowStyle: Double Hung
    doubleHung: Can you tell me more
```

### AFTER (Your Config)
```
Perfect! I've captured your preferences for Double Hung Windows.
Our team will help you find the perfect solution.
```

---

## All Options (Cheat Sheet)

```json
{
  "type": "fieldCollection",
  "config": {
    "collectionMode": "progressive",
    "initialMessage": "Hello!",
    "fields": "[...]",
    "storageKey": "FormAttributes",
    
    // NEW OPTIONS ?
    "completionMessage": "Custom message",
    "showCollectedDataInMessage": false,
    "dataHeaderMessage": "Optional header",
    "allowEarlyCompletion": false,
    "completionTriggerField": "fieldName",
    "earlyCompletionMessage": "Early exit message",
    
    // EXISTING OPTIONS
    "maxValidationRetries": 3,
    "allowSkipOptionalFields": true
  }
}
```

---

## Status

? Build successful  
? All fields optional  
? Backward compatible  
? No code changes needed  
? Ready to use now!  

---

## Next Step

Update your JSON config with new fields ? Done! ??

For detailed docs: `GUIDEDFLOW_COMPLETION_MESSAGE_ENHANCEMENT.md`

