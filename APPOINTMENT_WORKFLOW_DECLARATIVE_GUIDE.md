# Appointment Workflow with Declarative Logic

## Overview

This guide shows how to implement a complete multi-step appointment scheduling workflow using the declarative logic system. The workflow collects customer information sequentially and submits to CRM.

## Workflow Steps

```
1. Customer says "schedule appointment"
   ?
2. Prompt for phone/email
   ?
3. Collect contact info
   ?
4. Prompt for postal code
   ?
5. Collect postal code
   ?
6. Get counties for postal code
   ?
7. [If 1 county] Skip to step 9
   [If 2+ counties] Prompt for county selection
   ?
8. Collect county selection
   ?
9. Prompt for date/time preferences
   ?
10. Collect date/time
    ?
11. Submit to CRM with all collected data
    ?
12. Return confirmation
```

## JSON Configuration

```json
{
  "version": "1.0",
  "name": "Appointment Scheduling Workflow",
  "description": "Multi-step appointment collection with county auto-detection",
  
  "settings": {
    "maxContextChunks": 0,
    "similarityThreshold": 0.5,
    "temperature": 0.7,
    "maxTokens": 2048
  },
  
  "paths": [
    {
      "id": "appointment-workflow",
      "name": "Appointment Scheduling Workflow",
      "description": "Complete appointment collection flow",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": [
            "schedule", "appointment", "book", "reserve",
            "availability", "meeting", "consultation", "visit"
          ]
        }
      ],
      "actions": [
        {
          "type": "appointment_workflow_start",
          "config": {
            "step": "contact_info"
          },
          "outputVar": "workflowState"
        }
      ]
    }
  ],
  
  "fallback": {
    "id": "general-fallback",
    "actions": [
      {
        "type": "rag",
        "config": {
          "query": "{userInput}",
          "topK": 5
        }
      }
    ]
  }
}
```

## Action Types for Appointment Workflow

### `appointment_workflow_start`
Initiates the appointment collection workflow.

```json
{
  "type": "appointment_workflow_start",
  "config": {
    "step": "contact_info"
  },
  "outputVar": "workflowState"
}
```

### `appointment_collect_contact_info`
Prompts for phone number and/or email.

```json
{
  "type": "appointment_collect_contact_info",
  "config": {
    "required": ["phone_or_email"],
    "allowBoth": true
  },
  "inputVar": "workflowState",
  "outputVar": "updatedState"
}
```

### `appointment_prompt_postal_code`
Shows available postal codes.

```json
{
  "type": "appointment_prompt_postal_code",
  "config": {},
  "inputVar": "workflowState",
  "outputVar": "postalCodeOptions"
}
```

### `appointment_process_postal_code`
Processes postal code selection and gets counties.

```json
{
  "type": "appointment_process_postal_code",
  "config": {
    "postalCode": "{userInput}"
  },
  "inputVar": "workflowState",
  "outputVar": "countyOptions"
}
```

### `appointment_prompt_county`
Shows county options (if multiple).

```json
{
  "type": "appointment_prompt_county",
  "config": {},
  "inputVar": "countyOptions",
  "outputVar": "countySelectionPrompt"
}
```

### `appointment_process_county`
Processes county selection.

```json
{
  "type": "appointment_process_county",
  "config": {
    "countyId": "{selectedCountyId}"
  },
  "inputVar": "workflowState",
  "outputVar": "updatedState"
}
```

### `appointment_prompt_datetime`
Prompts for date/time preferences.

```json
{
  "type": "appointment_prompt_datetime",
  "config": {
    "county": "{countyName}"
  },
  "inputVar": "workflowState",
  "outputVar": "datetimePrompt"
}
```

### `appointment_submit_crm`
Submits collected data to CRM endpoint.

```json
{
  "type": "appointment_submit_crm",
  "config": {
    "endpoint": "https://your-crm.com/api/webleads",
    "timeout": 30
  },
  "inputVar": "workflowState",
  "outputVar": "crmConfirmation"
}
```

## State Management

The workflow state is tracked as it progresses through each step:

```csharp
public class AppointmentWorkflowStateDto
{
    public string CurrentStep { get; set; }          // "start", "contact_info", "postal_code", etc.
    public string PhoneNumber { get; set; }
    public string EmailAddress { get; set; }
    public string PostalCode { get; set; }
    public Guid? CountyId { get; set; }
    public string CountyName { get; set; }
    public List<CountyDto> AvailableCounties { get; set; }
    public string DateTimePreference { get; set; }
    public bool IsComplete { get; set; }
}
```

## CRM Payload Example

When submitting to CRM:

```json
{
  "phoneNumber": "+1-555-0123",
  "email": "customer@example.com",
  "postalCode": "90210",
  "countyId": "550e8400-e29b-41d4-a716-446655440000",
  "countyName": "Los Angeles",
  "dateTimePreference": "Next Tuesday morning",
  "storeId": "550e8400-e29b-41d4-a716-446655440001",
  "submittedAt": "2025-05-27T14:30:00Z",
  "source": "WebChat"
}
```

## C# Implementation Integration

Register the workflow handler in dependency injection:

```csharp
public class AppointmentWorkflowModule : AbpModule
{
    public override void PreInitialize()
    {
        IocManager.Register<IAppointmentWorkflowHandler, AppointmentWorkflowHandler>(DependencyLifeStyle.Transient);
    }
}
```

## Usage in WebChatAgentExecutor

```csharp
private readonly IAppointmentWorkflowHandler _appointmentWorkflowHandler;

public async Task<AgentResponseDto> HandleWorkflowAsync(Dataset dataset, string userPrompt)
{
    var logic = ParseAgentLogic(dataset.AgentLogic);
    var logicResult = await _logicEngine.EvaluateLogicAsync(logic, userPrompt);
    
    // For workflow actions
    foreach (var action in logicResult.ActionResults)
    {
        if (action.Action.Type == "appointment_workflow_start")
        {
            var state = new AppointmentWorkflowStateDto();
            var response = await _appointmentWorkflowHandler.StartAppointmentCollectionAsync(userPrompt, state);
            
            return new AgentResponseDto 
            { 
                Success = response.Success,
                MessageText = response.MessageText,
                NextAction = response.NextStep,
                WorkflowState = JsonSerializer.Serialize(response.UpdatedState)
            };
        }
    }
}
```

## Frontend Integration (Razor Pages)

Display workflow prompts and collect user input:

```html
@model ChatViewModel

<div id="appointment-workflow">
    <div id="workflow-message">@Model.Message</div>
    
    @if (Model.WorkflowStep == "contact_info")
    {
        <input type="tel" placeholder="Phone number" id="phone" />
        <input type="email" placeholder="Email" id="email" />
        <button onclick="submitContactInfo()">Next</button>
    }
    
    @if (Model.WorkflowStep == "postal_code")
    {
        <select id="postal-code-select">
            @foreach (var pc in Model.AvailablePostalCodes)
            {
                <option value="@pc.Code">@pc.Code - @pc.Description</option>
            }
        </select>
        <button onclick="submitPostalCode()">Continue</button>
    }
    
    @if (Model.WorkflowStep == "county")
    {
        <select id="county-select">
            @foreach (var county in Model.AvailableCounties)
            {
                <option value="@county.Id">@county.Name</option>
            }
        </select>
        <button onclick="submitCounty()">Continue</button>
    }
    
    @if (Model.WorkflowStep == "date_time")
    {
        <input type="text" placeholder="Preferred date and time" id="datetime-pref" />
        <button onclick="submitDateTime()">Complete</button>
    }
</div>

<script>
function submitContactInfo() {
    const phone = document.getElementById('phone').value;
    const email = document.getElementById('email').value;
    
    sendMessage({
        type: 'workflow_step',
        step: 'contact_info',
        phone: phone,
        email: email
    });
}

function submitPostalCode() {
    const postalCode = document.getElementById('postal-code-select').value;
    
    sendMessage({
        type: 'workflow_step',
        step: 'postal_code',
        postalCode: postalCode
    });
}

function submitCounty() {
    const countyId = document.getElementById('county-select').value;
    
    sendMessage({
        type: 'workflow_step',
        step: 'county',
        countyId: countyId
    });
}

function submitDateTime() {
    const datetime = document.getElementById('datetime-pref').value;
    
    sendMessage({
        type: 'workflow_step',
        step: 'date_time',
        dateTimePreference: datetime
    });
}
</script>
```

## API Endpoint for Workflow Steps

Create an endpoint to handle workflow progression:

```csharp
[ApiController]
[Route("api/[controller]")]
public class AppointmentWorkflowController : ControllerBase
{
    private readonly IAppointmentWorkflowHandler _workflowHandler;
    
    [HttpPost("step")]
    public async Task<IActionResult> ProcessWorkflowStep([FromBody] WorkflowStepRequest request)
    {
        var state = JsonSerializer.Deserialize<AppointmentWorkflowStateDto>(request.WorkflowState);
        
        var response = request.Step switch
        {
            "contact_info" => await _workflowHandler.PromptForPostalCodeAsync(
                new AppointmentWorkflowStateDto
                {
                    PhoneNumber = request.Phone,
                    EmailAddress = request.Email
                }
            ),
            
            "postal_code" => await _workflowHandler.ProcessPostalCodeSelectionAsync(
                request.PostalCode, 
                state
            ),
            
            "county" => await _workflowHandler.ProcessCountySelectionAsync(
                request.CountyId, 
                state
            ),
            
            "date_time" => await _workflowHandler.SubmitWebLeadToCrmAsync(
                request.DateTimePreference,
                state,
                "https://your-crm.com/api/webleads"
            ),
            
            _ => throw new InvalidOperationException($"Unknown step: {request.Step}")
        };
        
        return Ok(response);
    }
}

public class WorkflowStepRequest
{
    public string Step { get; set; }
    public string WorkflowState { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public string PostalCode { get; set; }
    public Guid CountyId { get; set; }
    public string DateTimePreference { get; set; }
}
```

## Summary

This declarative appointment workflow:

? **Declarative Configuration** - Entire flow is JSON-based  
? **Smart County Detection** - Auto-skips if only one county  
? **Progressive Collection** - One step at a time  
? **CRM Integration** - Automatic submission  
? **State Management** - Tracks progress through workflow  
? **Flexible UI** - Works with any frontend (Razor Pages, Blazor, SPA)  
? **No Hard-Coded Logic** - Add new workflows via JSON config  

