# Multiple Completion Triggers - Quick Reference

## Problem ? Solution

| Issue | Solution |
|-------|----------|
| Only one field can trigger | ? Now: Multiple fields supported |
| Same message for all exits | ? Now: Context-specific messages |
| No confirmation option | ? Now: Optional confirmation required |
| No routing flexibility | ? Now: Route to different paths |
| Priority conflicts unclear | ? Now: Priority system controls order |

---

## 30-Second Example

**Scenario:** User selects a service type that ends collection early

```json
{
  "allowEarlyCompletion": true,
  "completionTriggerFields": [
    {
      "fieldName": "serviceType",
      "triggerValues": ["Emergency", "Urgent"],
      "message": "We'll prioritize your {serviceType} request immediately!",
      "routeTo": "urgentPath",
      "priority": 1
    },
    {
      "fieldName": "serviceType",
      "triggerValues": ["QuoteOnly"],
      "message": "A quote specialist will contact you within 24 hours.",
      "routeTo": "quotePath",
      "priority": 2
    }
  ]
}
```

**Result:**
```
User: "I need Emergency service"
Bot: "We'll prioritize your Emergency request immediately!"
[Routes to urgentPath]
```

---

## Complete Configuration Template

```json
{
  "type": "fieldCollection",
  "config": {
    "collectionMode": "progressive",
    "initialMessage": "Let's get started...",
    "fields": "[...]",
    
    // Enable early completion
    "allowEarlyCompletion": true,
    
    // Define multiple triggers
    "completionTriggerFields": [
      {
        "fieldName": "issueType",           // Which field?
        "triggerValues": ["Fire", "Flood"], // Which values?
        "message": "Emergency dispatched!",  // What to say?
        "routeTo": "emergencyPath",          // Where to go?
        "priority": 1,                       // Check first
        "requireConfirmation": false,        // Confirm first?
        "confirmationPrompt": null           // What to ask?
      },
      {
        "fieldName": "serviceLevel",
        "triggerValues": ["Cancel"],
        "message": "Canceling your service...",
        "routeTo": "cancellationPath",
        "priority": 2,
        "requireConfirmation": true,
        "confirmationPrompt": "Are you sure you want to cancel?"
      }
    ]
  }
}
```

---

## Properties Explained

| Property | Purpose | Required? | Example |
|----------|---------|-----------|---------|
| `fieldName` | Which field triggers? | ? Yes | `"issueType"` |
| `triggerValues` | Which values trigger? | ? Yes | `["Emergency", "Urgent"]` |
| `message` | What to show user? | ? No* | `"Emergency team activated!"` |
| `routeTo` | Next path to route? | ? No | `"emergencyPath"` |
| `priority` | Check order? | ? No | `1` (lower = earlier) |
| `requireConfirmation` | Ask user first? | ? No | `true` / `false` |
| `confirmationPrompt` | Confirmation question? | ? No* | `"Are you sure?"` |

*If `requireConfirmation=true`, confirmationPrompt is recommended

---

## Real-World Scenarios

### Scenario 1: Support Tiers

```json
{
  "fieldName": "tier",
  "triggerValues": ["Enterprise"],
  "message": "Welcome to Enterprise! Your dedicated manager will contact you.",
  "routeTo": "enterprisePath",
  "priority": 1
},
{
  "fieldName": "tier",
  "triggerValues": ["Premium"],
  "message": "Premium support ready to assist you!",
  "routeTo": "premiumPath",
  "priority": 2
}
```

### Scenario 2: Service Type with Confirmation

```json
{
  "fieldName": "action",
  "triggerValues": ["CancelSubscription"],
  "message": "We've started your cancellation.",
  "routeTo": "cancellationPath",
  "priority": 1,
  "requireConfirmation": true,
  "confirmationPrompt": "Cancel subscription? This will end all services. Proceed?"
}
```

### Scenario 3: Issue Severity

```json
{
  "fieldName": "severity",
  "triggerValues": ["Critical"],
  "message": "?? Critical issue detected. Emergency team notified!",
  "routeTo": "emergencyPath",
  "priority": 1
},
{
  "fieldName": "severity",
  "triggerValues": ["Medium"],
  "message": "We'll help you soon.",
  "routeTo": "standardPath",
  "priority": 2
},
{
  "fieldName": "severity",
  "triggerValues": ["Low"],
  "message": null,  // Continue collecting
  "priority": 100
}
```

---

## Key Concepts

### Priority System
Lower number = checked first

```
1   ? Emergency (checked first)
2   ? Premium
50  ? Standard
100 ? Continue collecting (checked last)
```

### Placeholders
Use `{fieldName}` in messages:

```
{serviceType}    ? "Emergency"
{issueType}      ? "Water Leak"
{severity}       ? "Critical"
```

### Confirmation Flow
If `requireConfirmation: true`:

```
1. User selects trigger value
2. Bot asks: "Are you sure?"
3. User says: "Yes" / "No"
4. If Yes ? Show message + route
5. If No ? Continue collecting
```

### Routing
If `routeTo` is set:

```
Completion message shown
    ?
Route to specified path
    ?
Execute path's actions
```

---

## Backward Compatibility

Old single-field config still works:

```json
{
  "allowEarlyCompletion": true,
  "completionTriggerField": "appointmentType",    // Old field
  "earlyCompletionMessage": "Got it!"             // Old message
}
```

If `completionTriggerFields` is empty, uses old fields above.

---

## Common Patterns

### Pattern 1: Progressive Filtering
```json
{
  "fieldName": "productType",
  "triggerValues": ["Skylight"],           // Different product
  "message": null,                          // No completion
  "priority": 100
}
```

### Pattern 2: Escalation
```json
{
  "fieldName": "urgency",
  "triggerValues": ["Critical"],
  "message": "Critical issue - escalating...",
  "routeTo": "escalationPath",
  "priority": 1                             // Check first
}
```

### Pattern 3: Soft Completion (Continue Option)
```json
{
  "fieldName": "readyToProceed",
  "triggerValues": ["Yes"],
  "message": "Great! Let's continue.",
  "priority": 50
},
{
  "fieldName": "readyToProceed",
  "triggerValues": ["No"],
  "message": null,                          // Keep asking
  "priority": 100
}
```

### Pattern 4: Safe Confirmation
```json
{
  "fieldName": "action",
  "triggerValues": ["DeleteAccount"],
  "message": "Account deletion initiated.",
  "requireConfirmation": true,
  "confirmationPrompt": "?? DANGER: This cannot be undone. Delete account?",
  "priority": 1
}
```

---

## Testing Your Config

### Test 1: Basic Trigger
```
1. Set fieldName: "serviceType"
2. Set triggerValues: ["Emergency"]
3. Select value ? Should complete immediately
```

### Test 2: Priority Order
```
1. Create two triggers with different priorities
2. Select value that matches both
3. Lower priority should execute first
```

### Test 3: Confirmation
```
1. Set requireConfirmation: true
2. Select trigger value
3. Bot should ask confirmation
4. Answer No ? Continue collecting
5. Answer Yes ? Show message
```

### Test 4: Routing
```
1. Set routeTo: "urgentPath"
2. Select trigger value
3. Should route to specified path
4. Path's actions should execute
```

---

## Build Status

? Build successful  
? Backward compatible  
? Ready to use  

---

## Implementation Checklist

- [ ] Read this quick reference
- [ ] Review detailed guide: `GUIDEDFLOW_MULTIPLE_COMPLETION_TRIGGERS.md`
- [ ] Copy template config above
- [ ] Update your dataset's JSON
- [ ] Add trigger fields with priorities
- [ ] Test each scenario
- [ ] Deploy ?

---

## Quick Troubleshooting

| Issue | Solution |
|-------|----------|
| Trigger not firing | Check `fieldName` matches exactly, check `triggerValues` case-sensitive |
| Wrong trigger fires | Adjust `priority` (lower = first) |
| Message not showing | Check message is not null, use `{fieldName}` for placeholders |
| Doesn't route | Verify `routeTo` path exists, check spelling |
| Always asks confirmation | Check `requireConfirmation: true` vs false |

---

**Ready to use?** Start with the template above and customize for your needs! ??

