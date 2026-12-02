# GuidedFlow Completion Message Enhancement

## Problem Statement

When GuidedFlow field collection completes, it shows an awkward default message:

```
Thanks — I've finished collecting details for Topic:
    productLine: Windows
    windowStyle: Double Hung
    doubleHung: Can you tell me more
```

**Issues:**
- ? Shows raw field data dump
- ? Not user-friendly
- ? Can't customize message
- ? No control over what's displayed
- ? Doesn't support early completion (stopping early when certain choice selected)

## Solution

New enhancement to `FieldCollectionActionConfigDto` provides:

### 1. **Custom Completion Message** ?
Control the message shown when collection completes

### 2. **Hide/Show Field Data** ?
Choose whether to display collected fields or not

### 3. **Early Completion** ?
Stop collection immediately when certain field is answered

### 4. **Smart Transitions** ?
Guide user on what happens next

---

## New Configuration Options

### Basic: Custom Completion Message

**Before (Default):**
```
Thanks — I've finished collecting details for Topic:
    productLine: Windows
    windowStyle: Double Hung
    doubleHung: Can you tell me more
```

**After (Configured):**
```
Perfect! I've captured your preferences:
- Product Line: Windows
- Style: Double Hung
- Details: Can you tell me more

We'll use this information to find the best options for you.
```

**JSON Configuration:**
```json
{
  "type": "fieldCollection",
  "config": {
    "collectionMode": "progressive",
    "initialMessage": "Let me learn about your needs...",
    "fields": "[...]",
    "completionMessage": "Perfect! I've captured your preferences for {productLine} {windowStyle} windows. We'll use this to find the best options for you.",
    "showCollectedDataInMessage": false
  }
}
```

### Intermediate: Show Field Data with Header

**Result:**
```
Great! Here's what I collected:

productLine: Windows
windowStyle: Double Hung
doubleHung: Can you tell me more

Next, we'll prepare a customized recommendation.
```

**JSON Configuration:**
```json
{
  "type": "fieldCollection",
  "config": {
    "collectionMode": "progressive",
    "initialMessage": "Let me learn about your needs...",
    "fields": "[...]",
    "completionMessage": "Great! Here's what I collected:",
    "dataHeaderMessage": "Next, we'll prepare a customized recommendation.",
    "showCollectedDataInMessage": true
  }
}
```

### Advanced: Early Completion on Selection

**Scenario:**
- Collect: ProductLine, WindowStyle
- When user selects WindowStyle = "Custom" ? **Stop immediately**
- Don't ask for more fields
- Show special message

**Result:**
```
User: "I need a custom style"

Bot: Got it! You're interested in our custom window designs.
     Our specialist will contact you to discuss your unique vision.

[Collection ends - no more fields asked]
```

**JSON Configuration:**
```json
{
  "type": "fieldCollection",
  "config": {
    "collectionMode": "progressive",
    "initialMessage": "What type of windows are you looking for?",
    "fields": "[
      {
        \"fieldName\": \"productLine\",
        \"prompt\": \"What product line?\",
        \"dataType\": \"select\",
        \"allowedValues\": \"[\\\"Standard\\\", \\\"Premium\\\", \\\"Custom\\\"]\",
        \"order\": 1
      },
      {
        \"fieldName\": \"windowStyle\",
        \"prompt\": \"What style?\",
        \"dataType\": \"select\",
        \"allowedValues\": \"[\\\"Double Hung\\\", \\\"Casement\\\", \\\"Custom\\\"]\",
        \"order\": 2
      }
    ]",
    "completionMessage": "Perfect! I understand your needs.",
    "allowEarlyCompletion": true,
    "completionTriggerField": "windowStyle",
    "earlyCompletionMessage": "Got it! You're interested in our {windowStyle} designs. Our specialist will contact you to discuss your needs."
  }
}
```

---

## Complete Examples

### Example 1: Product Selection Flow

**Scenario:** User selects product and immediately moves to next step

**Configuration:**
```json
{
  "id": "productSelectionPath",
  "name": "Product Selection",
  "conditions": [{"type": "in", "value": "[\"looking for\", \"interested in\", \"want\", \"need\"]"}],
  "actions": [{
    "type": "fieldCollection",
    "config": {
      "collectionMode": "progressive",
      "initialMessage": "I'd love to help you find the perfect product! Let me ask a few questions.",
      "fields": "[
        {
          \"fieldName\": \"productLine\",
          \"displayName\": \"Product Line\",
          \"prompt\": \"What product line interests you?\",
          \"dataType\": \"select\",
          \"allowedValues\": \"[\\\"Windows\\\", \\\"Doors\\\", \\\"Skylights\\\"]\",
          \"required\": true,
          \"order\": 1
        },
        {
          \"fieldName\": \"style\",
          \"displayName\": \"Style\",
          \"prompt\": \"What style are you looking for?\",
          \"dataType\": \"select\",
          \"allowedValues\": \"[\\\"Modern\\\", \\\"Traditional\\\", \\\"Custom\\\"]\",
          \"required\": true,
          \"order\": 2
        }
      ]",
      "storageKey": "ProductPreferences",
      "completionMessage": "Excellent! Here's what you're looking for:",
      "dataHeaderMessage": "I'll find the best options that match your preferences.",
      "showCollectedDataInMessage": true,
      "allowEarlyCompletion": true,
      "completionTriggerField": "style",
      "earlyCompletionMessage": "Perfect! You're interested in {style} style {productLine}. Our expert team can create something truly special for you. Let's schedule a consultation."
    }
  }]
}
```

**User Conversation:**
```
User: "I'm interested in new windows"
Bot: "I'd love to help you find the perfect product! Let me ask a few questions.
      What product line interests you?"

User: "Windows"
Bot: "Great! What style are you looking for?"

User: "Custom"
Bot: "Perfect! You're interested in Custom style Windows. Our expert team 
     can create something truly special for you. Let's schedule a consultation."

[Collection ends immediately - doesn't ask for more fields]
```

### Example 2: Appointment Booking Flow

**Scenario:** Collect all appointment details with clean completion message

**Configuration:**
```json
{
  "type": "fieldCollection",
  "config": {
    "collectionMode": "progressive",
    "initialMessage": "?? I'll help you book an appointment. Let me gather your information.",
    "fields": "[
      {
        \"fieldName\": \"customerName\",
        \"displayName\": \"Full Name\",
        \"prompt\": \"What is your full name?\",
        \"dataType\": \"string\",
        \"required\": true,
        \"order\": 1
      },
      {
        \"fieldName\": \"customerEmail\",
        \"displayName\": \"Email\",
        \"prompt\": \"What is your email?\",
        \"dataType\": \"email\",
        \"required\": true,
        \"order\": 2
      },
      {
        \"fieldName\": \"preferredDate\",
        \"displayName\": \"Date\",
        \"prompt\": \"When would you like to meet? (MM/DD/YYYY)\",
        \"dataType\": \"date\",
        \"required\": true,
        \"order\": 3
      },
      {
        \"fieldName\": \"preferredTime\",
        \"displayName\": \"Time\",
        \"prompt\": \"What time works best for you?\",
        \"dataType\": \"select\",
        \"allowedValues\": \"[\\\"Morning (8-12)\\\", \\\"Afternoon (12-5)\\\", \\\"Evening (5-8)\\\"]\",
        \"required\": true,
        \"order\": 4
      }
    ]",
    "storageKey": "AppointmentAttributes",
    "completionMessage": "? Appointment confirmed!

?? **Booking Details:**
- Name: {customerName}
- Email: {customerEmail}
- Date: {preferredDate}
- Time: {preferredTime}

?? A confirmation has been sent to {customerEmail}.
We look forward to seeing you!",
    "showCollectedDataInMessage": false
  }
}
```

**User Conversation:**
```
User: "I want to schedule an appointment"
Bot: "?? I'll help you book an appointment. Let me gather your information.
      What is your full name?"

User: "Sarah Johnson"
Bot: "Nice to meet you, Sarah! What is your email?"

User: "sarah@example.com"
Bot: "Thanks! When would you like to meet? (MM/DD/YYYY)"

User: "03/15/2025"
Bot: "Perfect! What time works best for you?
      Morning (8-12) / Afternoon (12-5) / Evening (5-8)"

User: "Morning"
Bot: "? Appointment confirmed!

     ?? **Booking Details:**
     - Name: Sarah Johnson
     - Email: sarah@example.com
     - Date: 03/15/2025
     - Time: Morning (8-12)

     ?? A confirmation has been sent to sarah@example.com.
     We look forward to seeing you!"
```

### Example 3: Survey with Optional Early Exit

**Scenario:** User can exit survey early with satisfaction response

**Configuration:**
```json
{
  "type": "fieldCollection",
  "config": {
    "collectionMode": "progressive",
    "initialMessage": "We'd love your feedback! Just 3 quick questions.",
    "fields": "[
      {
        \"fieldName\": \"satisfaction\",
        \"displayName\": \"Overall Satisfaction\",
        \"prompt\": \"How satisfied are you with your purchase?\",
        \"dataType\": \"select\",
        \"allowedValues\": \"[\\\"Very Satisfied\\\", \\\"Satisfied\\\", \\\"Neutral\\\", \\\"Dissatisfied\\\"]\",
        \"required\": true,
        \"order\": 1
      },
      {
        \"fieldName\": \"recommend\",
        \"displayName\": \"Would You Recommend?\",
        \"prompt\": \"Would you recommend us to friends?\",
        \"dataType\": \"select\",
        \"allowedValues\": \"[\\\"Yes\\\", \\\"Maybe\\\", \\\"No\\\"]\",
        \"required\": true,
        \"order\": 2
      },
      {
        \"fieldName\": \"comments\",
        \"displayName\": \"Additional Comments\",
        \"prompt\": \"Any additional feedback?\",
        \"dataType\": \"textarea\",
        \"required\": false,
        \"order\": 3
      }
    ]",
    "storageKey": "SurveyResponses",
    "completionMessage": "Thank you for your feedback! We appreciate you taking the time.",
    "allowEarlyCompletion": true,
    "completionTriggerField": "satisfaction",
    "earlyCompletionMessage": "Thank you! We're glad to hear you're {satisfaction}. Your feedback helps us improve!"
  }
}
```

---

## Implementation Details

### When Completion Message Shows

**Standard Flow:**
1. Last required field is filled ?
2. Completion message displays
3. Collection ends

**Early Completion Flow:**
1. Trigger field is answered ?
2. Early completion message displays **immediately**
3. Collection ends (remaining fields skipped)
4. Data is saved with only answered fields

### Message Placeholders

In `completionMessage` and `earlyCompletionMessage`, use `{fieldName}` to inject values:

- `{customerName}` ? "Sarah Johnson"
- `{windowStyle}` ? "Double Hung"
- `{preferredDate}` ? "03/15/2025"
- `{satisfaction}` ? "Very Satisfied"

### Data Display Control

| Setting | Value | Result |
|---------|-------|--------|
| `showCollectedDataInMessage` | `false` | Only show custom completion message (default) ? |
| `showCollectedDataInMessage` | `true` | Show fieldName: fieldValue for each field |
| `dataHeaderMessage` | Set | Show before field data |
| `dataHeaderMessage` | Null | No header |

---

## Migration from Old Behavior

### Before (Default)
```
Thanks — I've finished collecting details for Topic:
    productLine: Windows
    windowStyle: Double Hung
    doubleHung: Can you tell me more
```

### After (With Config)
```
Perfect! I've captured your preferences for Windows Double Hung windows.
We'll use this to find the best options for you.
```

**Change Required:** Just add new fields to your JSON `config` for FieldCollectionActionConfigDto

**No Code Changes Needed** ? - It's all JSON configuration!

---

## Best Practices

### 1. **Match Tone to Brand**
```json
// Professional tone:
"completionMessage": "Thank you for providing those details. We'll prioritize your request."

// Friendly tone:
"completionMessage": "Awesome! Got everything I need. Let's find the perfect solution for you!"

// Technical tone:
"completionMessage": "Configuration complete. Processing your specifications..."
```

### 2. **Use Placeholders for Personalization**
```json
"completionMessage": "Perfect, {customerName}! Your appointment on {preferredDate} at {preferredTime} is confirmed.",
```

### 3. **Guide User on Next Steps**
```json
"earlyCompletionMessage": "Got it! You're interested in {style} {productLine}. Our team will reach out within 24 hours to discuss options.",
```

### 4. **Use Emojis for Visual Clarity**
```json
"completionMessage": "? All set! ?? Confirmation sent to {email}. We'll be in touch shortly! ??"
```

---

## JSON Schema Reference

```json
{
  "type": "fieldCollection",
  "config": {
    // Basic settings
    "collectionMode": "progressive|batch|optional",
    "initialMessage": "string",
    "fields": "JSON array as string",
    "storageKey": "string",
    
    // Completion message settings (NEW)
    "completionMessage": "string with {fieldName} placeholders",
    "showCollectedDataInMessage": "boolean (default: false)",
    "dataHeaderMessage": "string (optional)",
    
    // Early completion settings (NEW)
    "allowEarlyCompletion": "boolean (default: false)",
    "completionTriggerField": "fieldName (string)",
    "earlyCompletionMessage": "string with {fieldName} placeholders",
    
    // Validation settings
    "maxValidationRetries": "number (default: 3)",
    "allowSkipOptionalFields": "boolean (default: true)"
  }
}
```

---

## Summary

### What Changed
? **New configuration options** for completion messages
? **Control what's displayed** (raw data or custom message)
? **Early completion support** (stop when certain choice selected)
? **Smart transitions** (guide user on next steps)
? **Placeholder support** (personalize messages with field values)

### What's the Same
? Existing flows still work
? No code changes required
? Backward compatible
? All fields are optional
? Defaults to sensible behavior

### How to Use
1. Open your dataset's AgentLogic JSON
2. Find the `fieldCollection` action config
3. Add new fields: `completionMessage`, `showCollectedDataInMessage`, etc.
4. Test and verify
5. Done! ?

---

## Example JSON to Copy

Ready to use - just customize the messages:

```json
{
  "type": "fieldCollection",
  "config": {
    "collectionMode": "progressive",
    "initialMessage": "?? Let me help you find the perfect solution!",
    "fields": "[...]",
    "storageKey": "ProductPreferences",
    "completionMessage": "Excellent! Here's what I found for you:",
    "showCollectedDataInMessage": false,
    "dataHeaderMessage": "Based on your preferences, I recommend:",
    "allowEarlyCompletion": false,
    "maxValidationRetries": 3,
    "allowSkipOptionalFields": true
  }
}
```

---

**Ready to implement?** Update your dataset's AgentLogic JSON with these new configuration options! No code changes needed. ?

