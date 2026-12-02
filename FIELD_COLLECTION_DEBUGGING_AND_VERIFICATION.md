# Debugging Guide: Verifying Field Collection is Working

## How to Verify the Fix

### 1. Check Logs for Action Type Recognition

When you send: "I want to schedule an appointment"

**Look for logs showing:**
```
? Path matched: appointmentScheduling
? Action type: fieldCollection
? Executing ProcessFieldCollectionAsync
? Showing prompt: "What is your full name?"
```

**If you see:**
```
? Unknown action type: fieldCollection
```
Then the fix didn't apply properly.

---

### 2. Test Progressive Collection

#### Message 1
```
USER: "I want to schedule an appointment"

BOT RESPONSE:
?? I'd be happy to help you schedule an appointment! Let me collect some information from you.

**Full Name**

What is your full name?
```

? If you see this ? Fix is working

? If you see generic RAG response ? Fix not applied

#### Message 2
```
USER: "John Smith"

BOT RESPONSE:
**Email Address**

What is your email address?
```

? Shows next field ? Progressive collection works

#### Message 3
```
USER: "john@example.com"

BOT RESPONSE:
**Phone Number**

What is your phone number?
```

? Continues to next field ? Validation works

#### Message 4
```
USER: "(617) 555-1234"

BOT RESPONSE:
**Preferred Date**

What date would work best for you? (MM/DD/YYYY)
```

? Another field ? Collection progressing

#### Message 5
```
USER: "12/25/2024"

BOT RESPONSE:
**Preferred Time**

What time would you prefer?
Options: Morning (8am-12pm) / Afternoon (12pm-5pm) / Evening (5pm-8pm)
```

? Select field appears ? Field types work

#### Message 6
```
USER: "Morning"

BOT RESPONSE:
**Appointment Type**

Is this for a consultation or installation?
Options: Consultation / Installation / Follow-up
```

? Final select field

#### Message 7
```
USER: "Consultation"

BOT RESPONSE:
? Perfect! Your appointment request has been received.

?? **Appointment Details:**
- Name: John Smith
- Email: john@example.com
- Phone: (617) 555-1234
- Date: 12/25/2024
- Time: Morning (8am-12pm)
- Type: Consultation

A confirmation has been sent to john@example.com.
We look forward to seeing you!
```

? All fields collected + completion message ? **PERFECT! It's working!**

---

### 3. Verify Data Storage

After completion, check the ChatSession in database:

```sql
SELECT TOP 1 
    Id,
    Name,
    Email,
    Phone,
    AppointmentStatus,
    PreferredAppointmentDateTime,
    AppointmentNotes
FROM ChatSessions
ORDER BY CreationTime DESC
```

**Expected output:**
```
Id:                         [GUID]
Name:                       John Smith
Email:                      john@example.com
Phone:                      (617) 555-1234
AppointmentStatus:          Consultation
PreferredAppointmentDateTime: 2024-12-25 00:00:00
AppointmentNotes:           {"customerName":"John Smith","customerEmail":"john@example.com",...}
```

? Data stored correctly ? Storage working!

---

### 4. Troubleshooting Checklist

| Issue | Possible Cause | Check |
|-------|---|---|
| Still showing generic RAG response | Fix didn't apply | Review WebChatAgentExecutorV2.cs for fieldCollection case |
| Breaks on first response | IFieldCollectionService not resolved | Check DI registration |
| "Unknown action type" in logs | Fix didn't apply to WebChatLogicEngine | Check switch statement |
| Validation not working | FieldCollectionService issue | Check FieldCollectionService.cs |
| Data not storing | ChatSession not updated | Check AppointmentNotes mapping |
| Only first field shows | Data not persisting between calls | Check AppointmentNotes JSON deserialization |

---

### 5. Enable Debug Logging

In `appsettings.json`, set:

```json
"Logging": {
  "LogLevel": {
    "vectorapp.Configuration.Agents": "Debug",
    "vectorapp.Chat": "Debug"
  }
}
```

Then in code, you'll see detailed logs:

```
[DEBUG] WebChatLogicEngine: Evaluating logic for input: "I want to schedule"
[DEBUG] WebChatLogicEngine: Path 'appointmentScheduling' matched
[DEBUG] WebChatAgentExecutorV2: Executing action type: fieldCollection
[DEBUG] FieldCollectionService: Getting next field: customerName
[DEBUG] FieldCollectionService: Next prompt: "What is your full name?"
```

---

### 6. Common Issues & Solutions

#### Issue: "fieldCollection is not a recognized action type"
**Solution:** Restart debugger. The code was just added.

#### Issue: IFieldCollectionService not found
**Solution:** Verify FieldCollectionService.cs is in the project and DI is registered:
```csharp
// In DependencyInjection
services.AddScoped<IFieldCollectionService, FieldCollectionService>();
```

#### Issue: Prompts show but no progression
**Solution:** Check if AppointmentNotes is being saved. It needs to persist between calls.

#### Issue: Validation never passes
**Solution:** Check FieldCollectionService.ValidateFieldInput() is being called. Add logging.

#### Issue: Data not mapping to ChatSession fields
**Solution:** Verify collectedData keys match field names exactly (case-sensitive):
- `customerName` (not `name`)
- `customerEmail` (not `email`)
- `customerPhone` (not `phone`)
- etc.

---

### 7. Logs to Look For (Success)

```
? Evaluating logic 'Window World Multi-Path Agent' for input: I want to schedule
? Path 'appointmentScheduling' matched and executed successfully
? Logic path executed: Appointment Scheduling
? Executing fieldCollection action type
? ProcessFieldCollectionAsync called
? Deserializing 6 fields
? Current collected fields: 0
? Getting next field: customerName
? Showing prompt: What is your full name?
```

---

### 8. Logs to Look For (Failure)

```
? Unknown action type: fieldCollection
? No paths matched - executing fallback
? Failed to resolve IFieldCollectionService
? Field collection configuration is missing
? Error deserializing fields: [exception message]
```

---

## Validation Test Cases

### Test 1: Invalid Email
```
USER: "invalid-email"
BOT: "Please enter a valid email address."
```
? Should reject and re-prompt

### Test 2: Too Short Name
```
USER: "J"
BOT: "Please enter a name (2-100 characters)"
```
? Should reject

### Test 3: Valid Data
```
USER: "John Smith"
BOT: (moves to next field)
```
? Should accept and progress

### Test 4: Date in Past
```
USER: "01/01/2020"
BOT: "Please enter a future date"
```
? Should reject

### Test 5: Invalid Selection
```
USER: "InvalidOption"
BOT: "Please select from the available options"
```
? Should reject

---

## Performance Checks

- ? First field shows within 1 second
- ? Subsequent fields show within 500ms (data loading)
- ? Validation happens instantly
- ? Database save completes quickly

---

## Success Criteria

- [ ] Appointment condition matches when keywords present
- [ ] Field collection action type recognized (no "unknown" error)
- [ ] First field prompt displays
- [ ] Progressive prompts work (one per message)
- [ ] Validation enforces rules
- [ ] Completion message shows all collected data
- [ ] ChatSession stores data in AppointmentNotes
- [ ] Individual fields populate ChatSession properties
- [ ] Re-asking same appointment shows collected data persists
- [ ] No errors in logs

---

## Quick Test Command

If you can access the API directly:

```bash
curl -X POST "https://localhost:443/api/chat/executeAgent" \
  -H "Content-Type: application/json" \
  -d '{
    "datasetId": "your-dataset-guid",
    "userPrompt": "I want to schedule an appointment"
  }'
```

Expected response:
```json
{
  "success": true,
  "messageText": "?? I'd be happy to help you schedule...\n\nWhat is your full name?",
  "userPrompt": "I want to schedule an appointment"
}
```

If `messageText` contains "What is your full name?" ? ? **IT'S WORKING!**

---

## Final Verification

After all tests pass, you should be able to:

1. ? Say appointment-related phrase
2. ? Get first field prompt immediately
3. ? Answer all 6 fields progressively
4. ? Get completion summary
5. ? See data in ChatSession database
6. ? Re-start conversation and see persistence

**If all above work ? Field Collection is fully integrated!** ??

