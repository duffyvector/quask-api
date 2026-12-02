# Phase 4: Chat Integration Quick Start

## Overview
Integrate appointment scheduling with the chat interface so users can schedule appointments directly from the chat.

## What You Need to Do

### Step 1: Update WebChatAgentExecutor

**File:** `src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutor.cs`

#### Add Using Statement
```csharp
using vectorapp.Scheduling;
```

#### Update ExpandQuery() Method
Find the `ExpandQuery()` method and add appointment-related patterns:

```csharp
private string ExpandQuery(string query)
{
    if (string.IsNullOrWhiteSpace(query))
        return query;

    var queryLower = query.ToLower().Trim();

    return queryLower switch
    {
        // ... existing patterns ...
        
        // ADD THESE NEW PATTERNS:
        "appointment" or "schedule" or "book" => 
            "schedule appointment book appointment store location",
        "schedule appointment" or "book appointment" => 
            "I can help you schedule an appointment.",
        "when can i schedule" or "how do i book" => 
            "schedule appointment book appointment",
        
        // ... rest of patterns ...
        _ => query
    };
}
```

#### Update ExecuteAsync() Method
Find the `ExecuteAsync()` method and add appointment detection:

```csharp
public async Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt)
{
    try
    {
        Logger.Info($"Starting WebChat agent execution for dataset '{dataset.Name}' with prompt: {userPrompt}");

        // ADD THIS: Check if user wants to schedule appointment
        if (IsAppointmentRequest(userPrompt))
        {
            return HandleAppointmentRequest(userPrompt);
        }

        // ... rest of existing code ...
    }
    // ... rest of method ...
}
```

#### Add Helper Methods

Add these new methods to the class:

```csharp
/// <summary>
/// Checks if the user is asking to schedule an appointment
/// </summary>
private bool IsAppointmentRequest(string userPrompt)
{
    var lowerPrompt = userPrompt.ToLower();
    var appointmentKeywords = new[] 
    { 
        "appointment", "schedule", "book", "reserve", 
        "when can", "available time", "availability"
    };
    
    return appointmentKeywords.Any(keyword => lowerPrompt.Contains(keyword));
}

/// <summary>
/// Handles appointment scheduling requests
/// </summary>
private WebChatAgentResponseDto HandleAppointmentRequest(string userPrompt)
{
    var response = new WebChatAgentResponseDto
    {
        Success = true,
        MessageText = @"I'd be happy to help you schedule an appointment! ??

Our scheduling system will guide you through:
1. **Enter your postal code** - Find your nearest location
2. **Select your county** - If multiple counties serve your area
3. **Choose your date & time** - See available appointment slots
4. **Provide your contact info** - We'll confirm your details
5. **Get confirmation** - You'll receive a confirmation number

**[Schedule Your Appointment](/appointments/schedule)**

Or, if you'd prefer to call directly, I can help you find store contact information for your area. What would you like to do?",
        UserPrompt = userPrompt,
        HasData = true,
        SourceReferences = new List<SourceReferenceDto>()
    };

    return response;
}
```

### Step 2: Inject AppointmentSchedulingService (Optional)

If you want to provide store information directly in the chat response, inject the service:

```csharp
private readonly IAppointmentSchedulingService _appointmentSchedulingService;

public WebChatAgentExecutor(
    // ... existing injections ...
    IAppointmentSchedulingService appointmentSchedulingService)
{
    // ... existing assignments ...
    _appointmentSchedulingService = appointmentSchedulingService;
}
```

Then you can enhance the response with store information if postal code is provided.

### Step 3: Test Chat Integration

1. **Run the application**
2. **Open the chat interface**
3. **Try these messages:**
   - "I want to schedule an appointment"
   - "Can I book an appointment?"
   - "When can I schedule?"
   - "I'd like to reserve a time"

4. **Expected Response:**
   - Claude welcomes the user
   - Provides the scheduling link
   - Offers to help with other questions

### Step 4: Deploy

```bash
# Build
dotnet build

# If successful, commit changes
git add -A
git commit -m "feat: add appointment scheduling chat integration"
```

---

## Example Chat Conversation

```
User: "I want to schedule an appointment"

Claude: "I'd be happy to help you schedule an appointment! ??

Our scheduling system will guide you through:
1. Enter your postal code - Find your nearest location
2. Select your county - If multiple counties serve your area
3. Choose your date & time - See available appointment slots
4. Provide your contact info - We'll confirm your details
5. Get confirmation - You'll receive a confirmation number

[Schedule Your Appointment](/appointments/schedule)

Or, if you'd prefer to call directly, I can help you find store contact 
information for your area. What would you like to do?"

User clicks link ? Redirected to /appointments/schedule form
User completes form ? Appointment created ? Confirmation shown
```

---

## Implementation Tips

### Detecting Appointment Requests
The `IsAppointmentRequest()` method checks for keywords. You can customize:
- Add more keywords: "consultation", "meeting", "visit"
- Make it more intelligent by checking for specific products
- Use ML classification if needed

### Custom Responses
Customize the appointment response based on context:
```csharp
// If user is asking about a specific product
if (userPrompt.ToLower().Contains("window"))
{
    messageText = "Great! We can help you schedule a **window installation** appointment...";
}

// If user mentioned urgency
if (userPrompt.ToLower().Contains("urgent") || userPrompt.ToLower().Contains("asap"))
{
    messageText = "I understand this is urgent. Let's get you scheduled ASAP...";
}
```

### Tracking Conversions
Add analytics to track:
- How many users click the scheduling link
- How many complete appointments
- Average time to schedule

### A/B Testing
Try different response formats:
- More formal vs casual tone
- Different call-to-action text
- Different link styling

---

## Common Issues & Solutions

### Issue: Chat doesn't detect appointment request
**Solution:** Check `IsAppointmentRequest()` keywords match user input

### Issue: Link to form doesn't work
**Solution:** Verify URL is `/appointments/schedule` and routes are configured

### Issue: Form doesn't load
**Solution:** Check page model is in correct folder: `Pages/Appointments/ScheduleAppointment.cshtml.cs`

---

## Time Estimate
Phase 4 implementation: **30 minutes**

---

## Files Modified
- `src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutor.cs`

## Files Created
- None (all integration is in existing file)

## Build Status
Should still be ? successful after changes

---

## Next Steps

After Phase 4 is complete:
1. **Phase 5:** Testing (unit tests, integration tests)
2. **Phase 6:** Polish & Deployment (email, configuration)
3. **Phase 7:** Admin Features (dashboard, reporting)

Reference: `APPOINTMENT_SCHEDULING_IMPLEMENTATION_CHECKLIST.md`
