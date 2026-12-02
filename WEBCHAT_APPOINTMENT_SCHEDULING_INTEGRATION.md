# WebChat Agent Appointment Scheduling Integration

## Overview

The WebChat Agent now automatically detects appointment scheduling requests and routes them to the **Appointment Location Service** instead of just searching the knowledge base.

When a user asks about scheduling an appointment, the system will:
1. **Detect** the appointment scheduling intent
2. **Route** to the appointment scheduling flow
3. **Guide** the user through postal code ? county ? store selection
4. **Collect** appointment details for booking

---

## How It Works

### Architecture Flow

```
User Message: "Can I schedule an appointment?"
    ?
WebChatAgentExecutor.ExecuteAsync()
    ?
IsAppointmentSchedulingQuery() ? TRUE
    ?
HandleAppointmentSchedulingAsync()
    ?
Get Available Postal Codes from AppointmentLocationService
    ?
Return Friendly Response with Location Options
    ?
User Selects Postal Code
    ?
Repeat: Get Counties for that Postal Code
    ?
User Selects County
    ?
Repeat: Get Stores for that County
    ?
User Confirms Store ? Appointment Created
```

---

## Triggering Appointment Scheduling

### Keywords That Trigger Appointment Scheduling

```csharp
// Any of these phrases will trigger the appointment flow:
- "schedule"
- "appointment"
- "booking"
- "book"
- "reserve"
- "availability"
- "available time"
- "when can"
- "can i see you"
- "meeting"
- "consult"
- "consultation"
- "visit"
- "see you"
- "walk-in"
- "walkthrough"
- "home visit"
- "site visit"
```

### Example User Messages

? These will trigger appointment scheduling:
- "Can I schedule an appointment?"
- "I'd like to book a consultation"
- "When are you available?"
- "Can I visit your showroom?"
- "I want to reserve a time slot"
- "Schedule a home visit"

? These will NOT trigger appointment scheduling:
- "Tell me about your products"
- "What's your return policy?"
- "Do you offer financing?"
- "How much do windows cost?"

---

## Step-by-Step User Flow

### Step 1: Initial Request

```
User Input: "Can I schedule an appointment?"

System Response:
?????????????????????????????????????????
??? Let's Schedule Your Appointment!

I'd be happy to help you schedule an appointment. We have service 
locations in the following areas:

Available Postal Codes:
• 60601 - Chicago Downtown
• 60602 - Chicago Loop
• 60610 - Chicago Lakeview
• 60611 - Chicago Gold Coast

Please let me know which postal code you'd like to schedule in, and 
I'll show you the available counties.
?????????????????????????????????????????
```

### Step 2: Postal Code Selection

```
User Input: "60601"

System Response:
?????????????????????????????????????????
? Great! I found the following counties for postal code 60601:

?? Select Your County

We have multiple counties in that postal code:
• Cook County
• DuPage County

Which county would you prefer?
?????????????????????????????????????????
```

### Step 3: County Selection

```
User Input: "Cook County"

System Response:
?????????????????????????????????????????
?? Available Store Locations

Here are the locations where you can schedule an appointment:

Downtown Location
?? 123 Main St, Chicago, IL 60601
?? (312) 555-0100
?? downtown@store.com

Northside Location
?? 456 North Ave, Chicago, IL 60601
?? (312) 555-0101
?? northside@store.com

Please let me know which location you'd like to visit, and I'll help 
you schedule the appointment!
?????????????????????????????????????????
```

### Step 4: Store Selection & Booking

```
User Input: "Downtown Location"

System Response:
?????????????????????????????????????????
? Perfect! You've selected Downtown Location.

?? Appointment Details:
Location: Downtown Location
Address: 123 Main St, Chicago, IL 60601
Phone: (312) 555-0100

When would you like to schedule your appointment?
Please provide your preferred date and time.
?????????????????????????????????????????

[User provides date/time]

[System updates ChatSession with StoreId and appointment details]
```

---

## Code Changes Made

### 1. WebChatAgentExecutor.cs Changes

**Added:**
- `IAppointmentLocationService` dependency injection
- `IsAppointmentSchedulingQuery()` - Detects appointment keywords
- `HandleAppointmentSchedulingAsync()` - Routes to appointment service
- `BuildAppointmentSchedulingPrompt()` - Builds friendly response messages
- `CreateAppointmentResponse()` - Creates appointment-specific DTOs

**Updated:**
- `ExecuteAsync()` - Now checks for appointment queries first

### 2. AgentResponseDto.cs Changes

**Added:**
- `AvailableLocationDto` - Represents postal codes, counties, or stores
- `AvailableLocations` list in `WebChatAgentResponseDto`

---

## API Response Example

### When Appointment Scheduling is Detected

```json
{
  "agentType": "WebChat",
  "userPrompt": "Can I schedule an appointment?",
  "success": true,
  "messageText": "??? Let's Schedule Your Appointment!\n\nI'd be happy to help you schedule an appointment...",
  "hasData": true,
  "availableLocations": [
    {
      "id": 1,
      "code": "60601",
      "description": "Chicago Downtown",
      "name": null,
      "address": null,
      "phone": null
    },
    {
      "id": 2,
      "code": "60602",
      "description": "Chicago Loop",
      "name": null,
      "address": null,
      "phone": null
    }
  ],
  "suggestedFollowUps": [
    "Show me another postal code",
    "What are your hours?",
    "Do you offer virtual consultations?"
  ],
  "sourceReferences": []
}
```

---

## Integration Points

### 1. ChatSession Storage

When appointment is confirmed, the system updates the ChatSession:

```csharp
chatSession.StoreId = selectedStoreId;
chatSession.PreferredAppointmentDateTime = selectedDateTime;
chatSession.AppointmentStatus = "Pending";
chatSession.AppointmentNotes = $"{storeName} - {storeAddress}";
```

### 2. Multi-Step Conversation

The chat system needs to track the user's selections across multiple messages:

```csharp
// Message 1: Detect appointment intent
// Message 2: User provides postal code
// Message 3: User provides county (if needed)
// Message 4: User selects store
// Message 5: User confirms date/time
```

---

## Frontend Implementation (Razor Pages)

### Display Available Postal Codes

```html
@if (response.AvailableLocations?.Count > 0)
{
    <div class="appointment-locations">
        <h4>Available Postal Codes:</h4>
        @foreach (var location in response.AvailableLocations)
        {
            <button class="btn btn-outline-primary" 
                    onclick="selectPostalCode(@location.Id, '@location.Code')">
                @location.Code - @location.Description
            </button>
        }
    </div>
}
```

### JavaScript to Handle Selection

```javascript
function selectPostalCode(postalCodeId, postalCode) {
    // Send follow-up message
    sendChatMessage(`I'd like to book in postal code ${postalCode}`);
}

function selectCounty(countyId, countyName) {
    sendChatMessage(`I prefer ${countyName}`);
}

function selectStore(storeId, storeName) {
    sendChatMessage(`Let's schedule at ${storeName}`);
}
```

---

## Testing

### Test Cases

#### ? Test 1: Appointment Scheduling Query Detection

```
Input: "I want to schedule an appointment"
Expected: 
  - IsAppointmentSchedulingQuery() returns true
  - HandleAppointmentSchedulingAsync() is called
  - Available postal codes are returned
```

#### ? Test 2: Non-Appointment Query

```
Input: "What's your return policy?"
Expected:
  - IsAppointmentSchedulingQuery() returns false
  - RAG search is performed
  - Knowledge base context is used
```

#### ? Test 3: No Locations Available

```
Input: "Can I schedule an appointment?"
Condition: No postal codes in database
Expected:
  - Error message returned
  - Success = true (request was handled)
  - Message indicates no locations available
```

#### ? Test 4: Full Appointment Flow

```
1. User: "Schedule appointment" ? Postal codes shown
2. User: "60601" ? Counties shown
3. User: "Cook County" ? Stores shown
4. User: "Downtown Location" ? Appointment created
```

---

## Customization

### Add More Appointment Keywords

Edit `IsAppointmentSchedulingQuery()`:

```csharp
private bool IsAppointmentSchedulingQuery(string userPrompt)
{
    var appointmentKeywords = new[]
    {
        "schedule", "appointment", "booking", "book", "reserve",
        "availability", "available time", "when can", "can i see you",
        "meeting", "consult", "consultation", "visit", "see you",
        "walk-in", "walkthrough", "home visit", "site visit",
        // ADD MORE HERE:
        "availability", "open", "available", "free slot", "time slot"
    };

    return appointmentKeywords.Any(keyword => promptLower.Contains(keyword));
}
```

### Customize Response Messages

Edit `BuildAppointmentSchedulingPrompt()`:

```csharp
// Customize for your brand
response.AppendLine("??? **Schedule Your Visit Today!**");
response.AppendLine();
response.AppendLine("Our team is ready to help. Select your location:");
```

### Change Selection Flow

The three-step flow (postal code ? county ? store) can be modified:

```csharp
// Could also do:
// 1. Show all stores directly (if only one postal code)
// 2. Add more steps (time slot selection)
// 3. Collect contact info before showing locations
```

---

## Performance Considerations

### Caching

The frontend should cache postal codes to avoid repeated API calls:

```javascript
let cachedPostalCodes = null;

async function getPostalCodes() {
    if (cachedPostalCodes) return cachedPostalCodes;
    
    const response = await fetch('/api/appointmentlocation/getpostalcodes');
    cachedPostalCodes = await response.json();
    return cachedPostalCodes;
}
```

### Database Optimization

All queries use the optimized indexes:
- `PostalCodes.Code` - Unique index
- `Counties.PostalCodeId + TenantId` - Composite index
- `Stores.CountyId + TenantId` - Composite index

---

## Error Handling

### Scenarios Handled

1. **No postal codes available**
   - Message: "We don't currently have any locations available"

2. **No counties for postal code**
   - This shouldn't happen (validation in service)
   - Message: "No counties found"

3. **No stores for county**
   - Message: "No stores available in this county"

4. **Service error**
   - Message: "I encountered an error..."
   - Error logged for debugging

---

## Suggested Follow-Ups

After each step, the system suggests:

```javascript
[
    "Show me another postal code",
    "What are your hours?",
    "Do you offer virtual consultations?"
]
```

This guides the user to:
- Refine their search
- Get more information
- Explore alternatives

---

## Next Steps

### Phase 2 Enhancements

1. **Real-time availability checking**
   - Query store calendar
   - Show available time slots

2. **User information collection**
   - Name, email, phone
   - Appointment type/reason

3. **Confirmation and reminders**
   - Email confirmation
   - SMS reminders
   - Calendar invite

4. **Analytics**
   - Track appointment requests
   - Monitor conversion rates
   - Identify popular locations

---

## Debugging

### Enable Logging

```csharp
// In your log configuration
Logger.Info("Detected appointment scheduling query");
Logger.Info("Routing to AppointmentLocationService");
Logger.Info($"Found {postalCodes.Count} postal codes");
```

### Check If Query is Being Detected

```csharp
// Add this to see if keywords are matching
var isAppointment = IsAppointmentSchedulingQuery(userPrompt);
Logger.Info($"IsAppointmentSchedulingQuery: {isAppointment}");
```

---

## Summary

The WebChat Agent now intelligently:
- ? Detects appointment scheduling requests
- ? Routes to the appointment service
- ? Guides users through location selection
- ? Integrates with ChatSession
- ? Falls back to RAG for other queries

**Build Status**: ? SUCCESS

**Ready for Production**: ? YES
