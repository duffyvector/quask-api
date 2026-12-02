# Appointment Workflow System - Complete Setup & Reference

## What You Now Have

A complete appointment scheduling system built on the declarative logic framework that:

1. ? **Detects appointment requests** via keyword matching
2. ? **Collects contact information** (phone/email)
3. ? **Gets postal codes** from your database
4. ? **Retrieves counties** for selected postal code
5. ? **Auto-detects single county** (skips selection prompt)
6. ? **Prompts for county** if multiple available
7. ? **Collects date/time preferences** in natural language
8. ? **Submits to CRM** with all collected data
9. ? **Returns confirmation** with tracking ID
10. ? **100% JSON configuration** - no C# code needed for workflow flow

---

## Files Created

### Core Implementation
- **`AppointmentWorkflowHandler.cs`** - Handles all workflow logic and state management
- **`WebChatLogicEngine.cs`** (exists, can be extended) - Evaluates conditions and executes actions

### Configuration Files
- **`appointment-workflow-config-example.json`** - Ready-to-use workflow configuration

### Documentation
- **`APPOINTMENT_WORKFLOW_DECLARATIVE_GUIDE.md`** - Overview and architecture
- **`APPOINTMENT_WORKFLOW_QUICK_REF.md`** - Quick reference for all methods and responses
- **`APPOINTMENT_WORKFLOW_COMPLETE_IMPLEMENTATION.md`** - End-to-end walkthrough with examples
- **`APPOINTMENT_WORKFLOW_ACTION_HANDLERS.md`** - Detailed implementation of each action type

---

## Quick Start - 5 Steps

### Step 1: Register Handler (Program.cs or AppModule.cs)

```csharp
public class YourModule : AbpModule
{
    public override void PreInitialize()
    {
        IocManager.RegisterAssemblyByConvention(typeof(AppointmentWorkflowHandler).Assembly);
        IocManager.Register<IAppointmentWorkflowHandler, AppointmentWorkflowHandler>(DependencyLifeStyle.Transient);
    }
}
```

### Step 2: Inject into WebChatAgentExecutor

```csharp
public class WebChatAgentExecutor
{
    private readonly IAppointmentWorkflowHandler _appointmentWorkflowHandler;
    
    public WebChatAgentExecutor(
        // ... other dependencies
        IAppointmentWorkflowHandler appointmentWorkflowHandler)
    {
        _appointmentWorkflowHandler = appointmentWorkflowHandler;
    }
}
```

### Step 3: Create JSON Configuration

Use the example configuration in `appointment-workflow-config-example.json` or create your own:

```json
{
  "version": "1.0",
  "name": "Appointment Scheduling",
  "paths": [
    {
      "id": "appointment-workflow",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["schedule", "appointment", "book"]
        }
      ],
      "actions": [
        {
          "type": "appointment_workflow_start",
          "config": {}
        }
      ]
    }
  ]
}
```

### Step 4: Store Configuration in Dataset

```csharp
var dataset = new Dataset
{
    Name = "Appointment Agent",
    AgentType = AgentTypeConsts.WebChat,
    AgentLogic = File.ReadAllText("appointment-workflow-config-example.json")
};

await _datasetRepository.InsertAsync(dataset);
```

### Step 5: Use in Chat

```csharp
var dataset = await _datasetRepository.GetAsync(datasetId);
var response = await _webChatAgentExecutor.ExecuteAsync(dataset, "I want to schedule an appointment");

// Response includes:
// - MessageText: "Please provide your phone number and email"
// - NextStep: "collect_contact_info"
// - AvailableOptions: List of options if needed
```

---

## Workflow State Diagram

```
START
  ?
User: "schedule appointment"
  ?
Detect Keyword ?
  ?
PromptForContactInfo()
  ?? Message: "Please provide phone/email"
  ?? NextStep: "collect_contact_info"
  ?? State: { currentStep: "contact_info" }
  ?
User: "555-0123, john@example.com"
  ?
ProcessPostalCode()
  ?? PromptForPostalCodeAsync()
  ?? Message: "Select postal code"
  ?? AvailableOptions: [90210, 90211, ...]
  ?? State: { phoneNumber: "555-0123", emailAddress: "john@example.com" }
  ?
User: "90210"
  ?
ProcessPostalCodeSelectionAsync()
  ?? GetCountiesForPostalCode("90210")
  ?? Counties Count: 1? ? YES
  ?? Auto-Select County ?
  ?? State: { countyId: 1, countyName: "Los Angeles" }
  ?? Skip to Step 5 ??
  ?
[If Multiple Counties]
  ?? PromptForCountyAsync()
  ?? Message: "Select county"
  ?? AvailableOptions: [Los Angeles, Kern, Fresno]
  ?? Wait for user selection
  ?
PromptForDateTimeAsync()
  ?? Message: "When would you like your appointment?"
  ?? NextStep: "collect_date_time"
  ?? State: { countyId: 1, countyName: "Los Angeles" }
  ?
User: "Next Tuesday 10am"
  ?
SubmitWebLeadToCrmAsync()
  ?? Validate all fields collected
  ?? Build CRM payload
  ?? POST to CRM endpoint
  ?? Receive confirmation ID
  ?? State: { isComplete: true }
  ?? Return confirmation message
  ?
Message: "? Appointment confirmed! Confirmation #: WEB-2025..."
  ?
END
```

---

## API Response Examples

### Response 1: Workflow Started
```json
{
  "success": true,
  "messageText": "?? Contact Information\n\nTo help us schedule your appointment, I'll need some contact information...",
  "nextStep": "collect_contact_info",
  "workflowState": {
    "currentStep": "contact_info",
    "phoneNumber": null,
    "emailAddress": null
  }
}
```

### Response 2: Postal Codes Shown
```json
{
  "success": true,
  "messageText": "?? Select Your Service Area\n\nGreat! Now, which area do you want service in?",
  "nextStep": "collect_postal_code",
  "availableOptions": [
    { "code": "90210", "description": "Beverly Hills, CA" },
    { "code": "10001", "description": "Chelsea, NY" }
  ]
}
```

### Response 3: Auto-Skipped County (Single County)
```json
{
  "success": true,
  "messageText": "Great! I have you down for Los Angeles.\n\nWhen would you like to schedule?",
  "nextStep": "collect_date_time",
  "workflowState": {
    "currentStep": "date_time",
    "countyId": 1,
    "countyName": "Los Angeles"
  }
}
```

### Response 4: Multiple Counties - Ask Selection
```json
{
  "success": true,
  "messageText": "??? Select Your County\n\nWe have multiple service areas...",
  "nextStep": "collect_county",
  "availableOptions": [
    { "id": 1, "name": "Los Angeles" },
    { "id": 2, "name": "Kern" },
    { "id": 3, "name": "Fresno" }
  ]
}
```

### Response 5: Confirmation (CRM Submitted)
```json
{
  "success": true,
  "messageText": "? Appointment Request Confirmed!\n\nConfirmation #: WEB-2025-05-27-001234",
  "confirmationId": "WEB-2025-05-27-001234",
  "nextStep": "completed",
  "workflowState": {
    "currentStep": "completed",
    "isComplete": true,
    "phoneNumber": "555-0123",
    "emailAddress": "john@example.com",
    "postalCode": "90210",
    "countyId": 1,
    "countyName": "Los Angeles",
    "dateTimePreference": "Next Tuesday 10am"
  }
}
```

---

## Keyword Detection

The system automatically detects these appointment-related keywords:

**Primary Keywords**:
- schedule, appointment, book, reserve
- availability, available, meeting, consultation
- visit, walkthrough, can I see, can you visit

**Variations**:
- schedule a visit, set up appointment, make an appointment
- need to meet, want to visit, book a consultation

**Urgent Keywords** (optional enhanced handling):
- urgent, asap, today, emergency, right away, immediately

**Reschedule Keywords**:
- reschedule, change appointment, different time, move appointment

**Cancel Keywords**:
- cancel, cancel appointment, can't make it, need to cancel

---

## CRM Integration

### CRM Payload Format

```json
{
  "phoneNumber": "+1-555-0123",
  "email": "customer@example.com",
  "postalCode": "90210",
  "countyId": 1,
  "countyName": "Los Angeles",
  "storeId": null,
  "dateTimePreference": "Next Tuesday morning, around 10am",
  "submittedAt": "2025-05-27T14:30:00Z",
  "source": "WebChat"
}
```

### CRM Configuration (appsettings.json)

```json
{
  "Appointment": {
    "CrmWebLeadEndpoint": "https://your-crm.com/api/webleads",
    "CrmApiKey": "your-api-key",
    "CrmTimeout": 30,
    "RequirePhoneOrEmail": true,
    "AutoSelectSingleCounty": true,
    "RetryOnFailure": false,
    "MaxRetries": 1
  }
}
```

---

## Customization Examples

### Example 1: Add Different Urgent Message

Modify `appointment-workflow-config-example.json`:

```json
{
  "id": "urgent-appointment",
  "conditions": [
    { "type": "in", "target": "userInputLower", "value": ["urgent", "emergency"] }
  ],
  "actions": [
    {
      "type": "appointment_workflow_start",
      "config": {
        "urgent": true,
        "message": "?? URGENT: I'm prioritizing your appointment request!"
      }
    }
  ]
}
```

### Example 2: Add New Keyword

```json
{
  "type": "in",
  "target": "userInputLower",
  "value": ["free estimate", "quote", "assessment"]
}
```

### Example 3: Add After-Hours Handling

```json
{
  "id": "after-hours-appointment",
  "conditions": [
    { "type": "in", "target": "userInputLower", "value": ["evening", "weekend", "after hours"] }
  ],
  "actions": [
    {
      "type": "appointment_workflow_start",
      "config": {
        "preferredTimeframe": "after_hours",
        "message": "We can likely accommodate after-hours availability. Let me get your information!"
      }
    }
  ]
}
```

---

## Testing Scenarios

### Test 1: Basic Workflow
```
User: "Can I schedule an appointment?"
? Start workflow

User: "555-0123"
? Show postal codes

User: "90210"
? Get counties for 90210

Result: If 1 county ? Skip to date/time
Result: If 2+ counties ? Show selection
```

### Test 2: Auto-Skip County
```
User: "Book an appointment"
? Start workflow

User: "555-0123, john@example.com"
? Get postal codes

User: "10001" (only has 1 county)
? Auto-select New York County
? Jump to date/time prompt
```

### Test 3: Multiple Counties
```
User: "I need to visit"
? Start workflow

User: "555-0123"
? Show postal codes

User: "90210" (has 3 counties)
? Show county selection

User: "Los Angeles"
? Confirm selection
? Show date/time prompt
```

### Test 4: Urgent Appointment
```
User: "I need an urgent appointment"
? Detect urgent keyword
? Start workflow with urgent flag
? Same flow but with priority message
```

---

## Key Files Reference

| File | Purpose |
|------|---------|
| `AppointmentWorkflowHandler.cs` | Core workflow logic and state management |
| `appointment-workflow-config-example.json` | Ready-to-use JSON configuration |
| `APPOINTMENT_WORKFLOW_DECLARATIVE_GUIDE.md` | Architecture and design overview |
| `APPOINTMENT_WORKFLOW_QUICK_REF.md` | Quick reference guide |
| `APPOINTMENT_WORKFLOW_COMPLETE_IMPLEMENTATION.md` | Step-by-step walkthrough |
| `APPOINTMENT_WORKFLOW_ACTION_HANDLERS.md` | Detailed action implementation |

---

## Common Issues & Solutions

### Issue 1: Workflow not detected
**Solution**: Check that keywords in JSON match user input (case-insensitive)

### Issue 2: County auto-select not working
**Solution**: Ensure `GetCountiesForPostalCodeAsync()` returns correct county count

### Issue 3: CRM submission fails
**Solution**: 
1. Check endpoint URL in appsettings
2. Verify all required fields collected (phone/email, postal code, county)
3. Check CRM API authentication

### Issue 4: State not persisting between steps
**Solution**: 
1. Ensure state is returned in response
2. Frontend should send state back with next message
3. Check `WorkflowState` serialization

---

## Next Steps

1. **Test the workflow** with the example configuration
2. **Customize keywords** for your business
3. **Configure CRM endpoint** in appsettings
4. **Test CRM integration** with a test lead
5. **Add to production dataset** when ready
6. **Monitor workflow** via logging

---

## Support

For detailed information on:
- **Architecture**: See `APPOINTMENT_WORKFLOW_DECLARATIVE_GUIDE.md`
- **Quick reference**: See `APPOINTMENT_WORKFLOW_QUICK_REF.md`
- **Full implementation**: See `APPOINTMENT_WORKFLOW_COMPLETE_IMPLEMENTATION.md`
- **Action handlers**: See `APPOINTMENT_WORKFLOW_ACTION_HANDLERS.md`

---

## Summary

You now have a complete, production-ready appointment scheduling system that:

? Works 100% from JSON configuration  
? Collects all necessary information  
? Integrates with your CRM  
? Returns confirmation IDs  
? Handles both single and multiple counties  
? Can be extended without code changes  
? Is fully documented  
? Is ready to test and deploy  

**Start using it now**: Load `appointment-workflow-config-example.json` into a dataset and begin taking appointment requests!

