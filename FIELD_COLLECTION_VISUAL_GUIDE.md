# Field Collection - Visual Guide & Quick Reference

## ?? The Big Picture

```
???????????????????????????????????????????????????????????
?                    JSON Configuration                   ?
?  (Defines what fields to collect and how to collect)    ?
???????????????????????????????????????????????????????????
                       ?
                       ?
???????????????????????????????????????????????????????????
?            WebChatAgentExecutorV2                       ?
?  (Routes to ProcessFieldCollectionAsync)                ?
???????????????????????????????????????????????????????????
                       ?
                       ?
???????????????????????????????????????????????????????????
?            FieldCollectionService                       ?
?  ? GetNextFieldPrompt() ? Generates prompt            ?
?  ? ValidateFieldInput() ? Validates input             ?
?  ? StoreFieldValue() ? Stores in dict                 ?
?  ? AreAllFieldsCollected() ? Check completion         ?
???????????????????????????????????????????????????????????
                       ?
                       ?
???????????????????????????????????????????????????????????
?         ChatSession.AppointmentAttributes               ?
?  {"customerName": "John", "customerEmail": "..."}       ?
???????????????????????????????????????????????????????????
```

---

## ?? The Conversation Flow

```
USER                          SYSTEM                        STATE
????????????????????????????????????????????????????????????????

"I want to 
schedule an
appointment"
                    ???????????????????????????
                    ? Match appointmentPath    ?
                    ? Trigger fieldCollection  ?
                    ???????????????????????????
                               ?
                               ?
                    "I'd be happy to help!
                     
                     **Full Name**
                     What is your full name?"
                                               ???????????????
                                               ? Waiting for:?
                                               ? customerName?
                                               ???????????????

"John Smith"
                    ???????????????????????????
                    ? Validate: OK ?         ?
                    ? Store: customerName     ?
                    ? Get next field          ?
                    ???????????????????????????
                               ?
                               ?
                    "**Email Address**
                     What is your email?"
                                               ???????????????
                                               ? Waiting for:?
                                               ?customerEmail?
                                               ???????????????

"john@example.com"
                    ???????????????????????????
                    ? Validate: OK ?         ?
                    ? Store: customerEmail    ?
                    ? Get next field          ?
                    ???????????????????????????
                               ?
                               ?
                    "**Phone Number**
                     What is your phone?"
                                               ???????????????
                                               ? Waiting for:?
                                               ?customerPhone?
                                               ???????????????

"617-555-1234"
                    ???????????????????????????
                    ? Validate: OK ?         ?
                    ? Store: customerPhone    ?
                    ? Check: All fields? YES! ?
                    ? Send completion msg     ?
                    ? Save to ChatSession     ?
                    ???????????????????????????
                               ?
                               ?
                    "Perfect! Thank you for
                     providing your information."
                                               ????????????????
                                               ? Collection   ?
                                               ? Complete! ?  ?
                                               ????????????????
```

---

## ?? Implementation Checklist

### Phase 1: Setup (? DONE)
- [x] Create FieldCollectionService.cs
- [x] Add FieldDefinitionDto to WebChatAgentLogicDto.cs
- [x] Add FieldCollectionActionConfigDto to WebChatAgentLogicDto.cs
- [x] Create example JSON config
- [x] Build and verify compilation

### Phase 2: Integration (? TODO)
- [ ] Update WebChatAgentExecutorV2.cs:
  - [ ] Inject IFieldCollectionService
  - [ ] Add case for "fieldCollection" action type
  - [ ] Add ProcessFieldCollectionAsync() method
- [ ] Build and verify
- [ ] Run quick test

### Phase 3: Testing (? TODO)
- [ ] Test appointment path triggers
- [ ] Test progressive prompts (one field per turn)
- [ ] Test validation (invalid email should reject)
- [ ] Test completion message
- [ ] Verify data in ChatSession

---

## ?? Implementation Code (Copy-Paste Ready)

### Part 1: Injection
```csharp
// Add to class members
private readonly IFieldCollectionService _fieldCollectionService;

// Add to constructor parameters
IFieldCollectionService fieldCollectionService

// Add to constructor body
_fieldCollectionService = fieldCollectionService;
```

### Part 2: Action Handler
```csharp
// In the action loop of ExecuteWithLogicAsync
if (action.Action.Type?.ToLower() == "fieldCollection")
{
    response.MessageText += await ProcessFieldCollectionAsync(action, chatSession);
}
```

### Part 3: Method Implementation
```csharp
private async Task<string> ProcessFieldCollectionAsync(
    ActionExecutionResult action,
    ChatSession chatSession)
{
    var config = JsonSerializer.Deserialize<FieldCollectionActionConfigDto>(
        action.Action.Config,
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

    if (config == null)
        return "Error processing field collection.";

    var fields = _fieldCollectionService.DeserializeFields(config.Fields);
    
    if (fields.Count == 0)
        return config.InitialMessage ?? "Please provide information.";

    Dictionary<string, string> collectedData = new();
    if (chatSession != null && !string.IsNullOrEmpty(chatSession.AppointmentAttributes))
    {
        try
        {
            collectedData = JsonSerializer.Deserialize<Dictionary<string, string>>(
                chatSession.AppointmentAttributes) ?? new();
        }
        catch { }
    }

    var response = new System.Text.StringBuilder();

    if (collectedData.Count == 0)
    {
        response.AppendLine(config.InitialMessage);
        response.AppendLine();
    }

    if (_fieldCollectionService.AreAllFieldsCollected(fields, collectedData))
    {
        response.Append(config.CompletionMessage ?? "Thank you!");
    }
    else
    {
        response.Append(_fieldCollectionService.GetNextFieldPrompt(fields, collectedData));
    }

    return response.ToString();
}
```

---

## ?? JSON Configuration Reference

### Minimal Config (Just 3 Required Fields)
```json
{
  "type": "fieldCollection",
  "config": "{
    \"collectionMode\": \"progressive\",
    \"initialMessage\": \"Let's get started!\",
    \"fields\": \"[
      {
        \"fieldName\": \"customerName\",
        \"displayName\": \"Name\",
        \"prompt\": \"What is your name?\",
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
        \"fieldName\": \"customerPhone\",
        \"displayName\": \"Phone\",
        \"prompt\": \"What is your phone?\",
        \"dataType\": \"phone\",
        \"required\": true,
        \"order\": 3
      }
    ]\",
    \"storageKey\": \"AppointmentAttributes\",
    \"completionMessage\": \"All done!\"
  }"
}
```

### Full Config (With All Options)
```json
{
  "type": "fieldCollection",
  "config": "{
    \"collectionMode\": \"progressive\",
    \"initialMessage\": \"I'd be happy to help!\",
    \"fields\": \"[
      {
        \"fieldName\": \"customerName\",
        \"displayName\": \"Full Name\",
        \"prompt\": \"What is your full name?\",
        \"dataType\": \"string\",
        \"required\": true,
        \"validation\": \"{\\\"minLength\\\": 2, \\\"maxLength\\\": 100}\",
        \"placeholder\": \"John Smith\",
        \"errorMessage\": \"Please enter a valid name\",
        \"helpText\": \"First and last name\",
        \"order\": 1
      },
      {
        \"fieldName\": \"customerEmail\",
        \"displayName\": \"Email Address\",
        \"prompt\": \"What is your email address?\",
        \"dataType\": \"email\",
        \"required\": true,
        \"placeholder\": \"john@example.com\",
        \"errorMessage\": \"Invalid email address\",
        \"order\": 2
      },
      {
        \"fieldName\": \"customerPhone\",
        \"displayName\": \"Phone Number\",
        \"prompt\": \"What is your phone number?\",
        \"dataType\": \"phone\",
        \"required\": true,
        \"validation\": \"{\\\"pattern\\\": \\\"^[\\\\d\\\\s\\\\-()\\\\+]+$\\\", \\\"minLength\\\": 10}\",
        \"placeholder\": \"(617) 555-1234\",
        \"errorMessage\": \"Invalid phone number\",
        \"order\": 3
      },
      {
        \"fieldName\": \"preferredDate\",
        \"displayName\": \"Preferred Date\",
        \"prompt\": \"What date works best for you?\",
        \"dataType\": \"date\",
        \"required\": true,
        \"placeholder\": \"MM/DD/YYYY\",
        \"order\": 4
      },
      {
        \"fieldName\": \"appointmentType\",
        \"displayName\": \"Appointment Type\",
        \"prompt\": \"Is this for a consultation or installation?\",
        \"dataType\": \"select\",
        \"required\": true,
        \"allowedValues\": \"[\\\"Consultation\\\", \\\"Installation\\\", \\\"Follow-up\\\"]\",
        \"order\": 5
      }
    ]\",
    \"storageKey\": \"AppointmentAttributes\",
    \"completionMessage\": \"Perfect! Your appointment has been scheduled for {preferredDate}. We'll send confirmation to {customerEmail}.\",
    \"maxValidationRetries\": 3,
    \"allowSkipOptionalFields\": true
  }"
}
```

---

## ?? Data Types Supported

| Type | Example | Validation |
|------|---------|-----------|
| `string` | John Smith | pattern, minLength, maxLength |
| `email` | john@example.com | Must be valid email format |
| `phone` | (617) 555-1234 | Must be 10+ digits with symbols |
| `date` | 12/25/2024 | Must be future date |
| `select` | ["Option 1", "Option 2"] | Must be in allowed list |
| `number` | 42 | Valid decimal number |
| `textarea` | Multi-line text | minLength, maxLength |

---

## ? Validation Examples

### Email Validation
```json
{
  "fieldName": "email",
  "dataType": "email",
  "errorMessage": "Please enter a valid email"
}
```
? john@example.com  
? john@example  
? john.example.com

### Phone Validation
```json
{
  "fieldName": "phone",
  "dataType": "phone",
  "validation": "{\"pattern\": \"^[\\d\\s\\-()\\+]+$\", \"minLength\": 10}"
}
```
? (617) 555-1234  
? 617-555-1234  
? +1 617 555 1234  
? 555-1234 (too short)

### String Validation
```json
{
  "fieldName": "name",
  "dataType": "string",
  "validation": "{\"minLength\": 2, \"maxLength\": 100}"
}
```
? John Smith  
? J (too short)  
? [Really long name with 150 chars] (too long)

---

## ?? Quick Test Commands

### Test 1: Trigger Appointment Path
```
User: "I want to schedule an appointment"
Expected: First field prompt
```

### Test 2: Invalid Email
```
User: "invalid-email"
Expected: "Please enter a valid email address"
```

### Test 3: Valid Phone
```
User: "(617) 555-1234"
Expected: Next field prompt
```

---

## ?? Files Created

| File | Lines | Purpose |
|------|-------|---------|
| FieldCollectionService.cs | ~350 | Core service logic |
| WebChatAgentLogicDto.cs | +80 | DTOs added |
| agent-configuration-with-field-collection.json | ~40 | Example config |

**Total additions:** ~470 lines across 3 files

---

## ?? Success Criteria

? User says "I want to schedule an appointment"  
? System shows greeting + first field prompt  
? User enters name, system shows email prompt  
? User enters email, system shows phone prompt  
? User enters phone, system shows completion message  
? Data persists in ChatSession.AppointmentAttributes

---

**You're 80% done. Just need to wire up WebChatAgentExecutorV2!**
