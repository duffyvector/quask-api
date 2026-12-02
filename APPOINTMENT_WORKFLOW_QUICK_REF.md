# Appointment Workflow - Quick Reference

## Complete Workflow JSON

```json
{
  "version": "1.0",
  "name": "Appointment Scheduling",
  "description": "Phone/Email ? Postal Code ? County ? DateTime ? CRM",
  
  "paths": [
    {
      "id": "start-appointment",
      "name": "Start Appointment Workflow",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["schedule", "appointment", "book", "reserve", "visit", "consultation"]
        }
      ],
      "actions": [
        {
          "type": "appointment_workflow_start",
          "config": {},
          "outputVar": "workflow"
        }
      ]
    }
  ]
}
```

## CSharp Workflow Handler Methods

### 1. Start Appointment
```csharp
var response = await workflowHandler.StartAppointmentCollectionAsync(userInput, null);
// Returns prompt for phone/email
```

### 2. Prompt for Postal Code
```csharp
var response = await workflowHandler.PromptForPostalCodeAsync(state);
// Returns list of available postal codes
```

### 3. Process Postal Code Selection
```csharp
var response = await workflowHandler.ProcessPostalCodeSelectionAsync("90210", state);
// Returns counties for postal code, or skips if only one county
```

### 4. Prompt for County (if multiple)
```csharp
var response = await workflowHandler.PromptForCountyAsync(counties, state);
// Returns county selection prompt
```

### 5. Process County Selection
```csharp
var response = await workflowHandler.ProcessCountySelectionAsync(countyId, state);
// Updates state, moves to date/time
```

### 6. Prompt for Date/Time
```csharp
var response = await workflowHandler.PromptForDateTimeAsync(state);
// Returns date/time preference prompt
```

### 7. Submit to CRM
```csharp
var response = await workflowHandler.SubmitWebLeadToCrmAsync(
    "Next Tuesday 10am", 
    state,
    "https://crm.example.com/api/webleads"
);
// Returns confirmation with ID
```

## Workflow State

```csharp
var state = new AppointmentWorkflowStateDto
{
    CurrentStep = "contact_info",     // Current step
    PhoneNumber = "+1-555-0123",      // From step 1
    EmailAddress = "user@example.com", // From step 1
    PostalCode = "90210",              // From step 2
    CountyId = Guid.NewGuid(),         // From step 4
    CountyName = "Los Angeles",        // From step 4
    DateTimePreference = "Tuesday 10am", // From step 6
    IsComplete = false                 // True after submission
};
```

## JSON Configuration - Step by Step

### Step 1: Detect Appointment Request
```json
{
  "conditions": [
    {
      "type": "in",
      "target": "userInputLower",
      "value": ["schedule", "appointment"]
    }
  ]
}
```

### Step 2: Collect Contact Info
```json
{
  "type": "appointment_collect_contact_info",
  "config": {
    "required": ["phone_or_email"]
  }
}
```

### Step 3: Show Postal Codes
```json
{
  "type": "appointment_prompt_postal_code",
  "config": {}
}
```

### Step 4: Process Postal Code
```json
{
  "type": "appointment_process_postal_code",
  "config": {}
}
```

### Step 5: Show Counties (if multiple)
```json
{
  "type": "appointment_prompt_county",
  "config": {}
}
```

### Step 6: Show Date/Time Prompt
```json
{
  "type": "appointment_prompt_datetime",
  "config": {}
}
```

### Step 7: Submit to CRM
```json
{
  "type": "appointment_submit_crm",
  "config": {
    "endpoint": "https://your-crm.com/api/webleads"
  }
}
```

## API Response Example

### Contact Info Response
```json
{
  "success": true,
  "messageText": "Please provide your phone number and/or email.",
  "nextStep": "collect_contact_info",
  "updatedState": { ... }
}
```

### Postal Code Response (Multiple Counties)
```json
{
  "success": true,
  "messageText": "We have multiple counties in that area. Which county?",
  "nextStep": "collect_county",
  "availableOptions": [
    { "id": "...", "name": "County 1" },
    { "id": "...", "name": "County 2" }
  ]
}
```

### Postal Code Response (Single County - Auto-skip)
```json
{
  "success": true,
  "messageText": "Great! When would you like your appointment?",
  "nextStep": "collect_date_time",
  "updatedState": { 
    "currentStep": "date_time",
    "countyId": "...",
    "countyName": "Los Angeles"
  }
}
```

### CRM Submission Response
```json
{
  "success": true,
  "messageText": "Your appointment request has been submitted!",
  "confirmationId": "WEB-2025-05-27-001234",
  "nextStep": "completed",
  "updatedState": {
    "currentStep": "completed",
    "isComplete": true
  }
}
```

## Common Patterns

### Pattern 1: Sequential Steps
```json
[
  { "type": "appointment_workflow_start" },
  { "type": "appointment_collect_contact_info" },
  { "type": "appointment_prompt_postal_code" },
  { "type": "appointment_process_postal_code" }
]
```

### Pattern 2: Conditional County Prompt
```json
{
  "conditions": [
    {
      "type": "greaterThan",
      "target": "countyCount",
      "value": 1
    }
  ],
  "actions": [
    { "type": "appointment_prompt_county" }
  ]
}
```

### Pattern 3: State Validation
```json
{
  "conditions": [
    { "type": "hasProperty", "target": "workflowState", "value": "phoneNumber" },
    { "type": "hasProperty", "target": "workflowState", "value": "postalCode" }
  ],
  "actions": [
    { "type": "appointment_submit_crm" }
  ]
}
```

## Error Handling

```json
{
  "stopOnError": true,
  "actions": [
    {
      "type": "appointment_submit_crm",
      "config": {
        "endpoint": "https://crm.example.com/api/webleads",
        "timeout": 30
      }
    }
  ]
}
```

## Testing

Test with these user inputs:

```
"I want to schedule an appointment"
? Should start workflow

"Can I book a visit?"
? Should detect as appointment

"I'd like to reserve some time"
? Should match booking keyword
```

## Integration Steps

1. ? Add `IAppointmentWorkflowHandler` to dependency injection
2. ? Inject into WebChatAgentExecutorV2
3. ? Add workflow action handlers to logic engine
4. ? Configure appointment logic JSON in dataset
5. ? Setup CRM endpoint URL in appsettings
6. ? Test workflow end-to-end

## Summary

| Step | Input | Output |
|------|-------|--------|
| 1 | User says "book appointment" | Prompt for phone/email |
| 2 | User provides contact info | Show postal codes |
| 3 | User selects postal code | Get counties |
| 4 | If 1 county, skip; If 2+, show list | County selected |
| 5 | County selected | Prompt for date/time |
| 6 | User provides date/time | Submit to CRM |
| 7 | CRM response | Confirmation ID |

Everything is controlled by JSON - no C# code changes needed for workflow flow!

