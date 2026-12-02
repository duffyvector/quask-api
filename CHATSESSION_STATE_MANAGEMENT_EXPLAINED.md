# ChatSession State Management for Field Collection

## What Was Fixed

The agent logic now properly uses `ChatSession` to maintain state across multiple conversation turns:

### 1. **Active Path Tracking**
- Current executed path ID/name is stored in `ChatSession.AppointmentStatus`
- Allows the agent to remember which path is currently active
- When the next message comes in, the logic can detect we're mid-field-collection

### 2. **Collected Fields Persistence**
- Fields collected are stored in `ChatSession.AppointmentNotes` (as JSON)
- `BuildSessionContext()` loads previously collected fields back into context
- `ProcessFieldCollectionAsync()` uses this to continue progressive collection
- When user provides a field value, it's added to the existing data

### 3. **Database Persistence**
- After each turn, `ChatSession` is updated in the database
- Changes include:
  - `AppointmentStatus` ? Active path ID
  - `AppointmentNotes` ? Collected fields (JSON)
  - Individual fields like `Name`, `Email`, `Phone`, `PostalCode`, `County`

## Flow Example

### Turn 1: User says "I want to schedule an appointment"
```
1. Logic engine routes to "appointmentScheduling" path
2. Path executes fieldCollection action
3. First field prompt shown: "What is your full name?"
4. ChatSession saved:
   - AppointmentStatus = "appointmentPath"
   - AppointmentNotes = "{}"  (empty, waiting for first field)
```

### Turn 2: User says "John Smith"
```
1. Logic loads ChatSession
   - BuildSessionContext() detects activePath = "appointmentPath"
   - Loads existing fields from AppointmentNotes
2. Logic routes to "appointmentScheduling" again (same keywords)
3. ProcessFieldCollectionAsync():
   - Finds "John Smith" matches customerName field
   - Asks next field: "What is your email address?"
   - Saves: AppointmentNotes = {"customerName": "John Smith"}
4. ChatSession updated with collected field
```

### Turn 3: User says "john@example.com"
```
1. ChatSession loaded with previous state
2. Logic routes to "appointmentScheduling" again
3. ProcessFieldCollectionAsync():
   - Loads: {"customerName": "John Smith"}
   - Finds "john@example.com" matches customerEmail
   - Asks next field: "What is your phone number?"
   - Saves: AppointmentNotes = {"customerName": "John Smith", "customerEmail": "john@example.com"}
```

### Turn N: All fields collected
```
1. ProcessFieldCollectionAsync() detects all fields collected
2. Shows completion message with placeholders filled in
3. ChatSession.Name = "John Smith"
4. ChatSession.Email = "john@example.com"
5. ChatSession.Phone = "..."
6. All fields saved to database
```

## Key Implementation Details

### SaveChatSession
```csharp
// In ExecuteWithLogicAsync, after actions complete:
if (chatSession != null)
{
    var chatSessionRepository = IocManager.Instance.Resolve<IRepository<ChatSession, Guid>>();
    await chatSessionRepository.UpdateAsync(chatSession);
}
```

### Load Previous State
```csharp
// In BuildSessionContext:
context["activePath"] = session.AppointmentStatus;
context["collectedFields"] = JsonSerializer.Deserialize<Dictionary<string, string>>(session.AppointmentNotes);
```

### Use in Field Collection
```csharp
// In ProcessFieldCollectionAsync:
Dictionary<string, string> collectedData = new();
if (chatSession != null && !string.IsNullOrEmpty(chatSession.AppointmentNotes))
{
    collectedData = JsonSerializer.Deserialize<Dictionary<string, string>>(chatSession.AppointmentNotes);
}

// GetNextFieldPrompt() uses existing collected data to know what's next
fieldCollectionService.GetNextFieldPrompt(fields, collectedData);
```

## Testing Progressive Collection

**Test case:** Appointment booking with 3 fields

**Turn 1:** "I want to schedule an appointment"
```
Response: "What is your full name?"
DB: AppointmentStatus = "appointmentPath", AppointmentNotes = "{}"
```

**Turn 2:** "John Smith"
```
Response: "What is your email address?"
DB: AppointmentStatus = "appointmentPath", AppointmentNotes = "{\"customerName\":\"John Smith\"}"
```

**Turn 3:** "john@example.com"
```
Response: "What is your phone number?"
DB: AppointmentStatus = "appointmentPath", AppointmentNotes = "{\"customerName\":\"John Smith\",\"customerEmail\":\"john@example.com\"}"
```

**Turn 4:** "555-1234"
```
Response: "Thank you! Your appointment is confirmed..."
DB: AppointmentStatus = "appointmentPath", AppointmentNotes = "{...all 3 fields...}", Name = "John Smith", Email = "john@example.com", Phone = "555-1234"
```

## What the WebChat Agent Needs

1. ? **ChatSession passed to ExecuteInternalAsync** - Provides state across turns
2. ? **AppointmentNotes field** - Stores collected fields as JSON
3. ? **AppointmentStatus field** - Stores active path ID
4. ? **Database persistence** - SaveAsync updates the session
5. ? **IFieldCollectionService** - Gets next field based on collected data

All implemented and integrated!

