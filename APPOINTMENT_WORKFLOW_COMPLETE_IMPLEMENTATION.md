# Complete Appointment Workflow Implementation

## Overview

This guide provides a complete end-to-end implementation of the appointment workflow using the declarative logic system.

## Architecture Diagram

```
User Input
    ?
WebChatAgentExecutor
    ?
WebChatLogicEngine.EvaluateLogicAsync()
    ?
Conditions Match?
    ??? No: Try Fallback
    ?
    ??? Yes: "appointment workflow"
        ?
        AppointmentWorkflowHandler
        ??? PromptForContactInfoAsync()          [Prompt: Phone/Email]
        ??? PromptForPostalCodeAsync()           [Prompt: Postal Codes]
        ??? ProcessPostalCodeSelectionAsync()    [Get Counties]
        ??? PromptForCountyAsync() [if 2+]      [Prompt: County Selection]
        ??? ProcessCountySelectionAsync()        [Confirm County]
        ??? PromptForDateTimeAsync()             [Prompt: Date/Time]
        ??? SubmitWebLeadToCrmAsync()            [Submit & Confirm]
```

## JSON Configuration Example

```json
{
  "version": "1.0",
  "name": "Appointment Scheduling System",
  "description": "Multi-step appointment collection workflow",
  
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
      "description": "Complete appointment collection and CRM submission",
      
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": [
            "schedule", "appointment", "book", "reserve",
            "availability", "available", "meeting", "consultation",
            "visit", "walkthrough", "can i see", "can you visit",
            "home visit", "site visit"
          ]
        }
      ],
      
      "actions": [
        {
          "type": "appointment_workflow_start",
          "config": {},
          "outputVar": "workflow"
        }
      ],
      
      "nestedPaths": [
        {
          "id": "urgent-appointment",
          "name": "Urgent/Same-Day Appointment",
          "conditions": [
            {
              "type": "in",
              "target": "userInputLower",
              "value": ["urgent", "asap", "today", "emergency", "right away", "immediately"]
            }
          ],
          "actions": [
            {
              "type": "appointment_workflow_start",
              "config": {
                "urgent": true,
                "message": "I see this is urgent! Let me help you get scheduled as soon as possible."
              },
              "outputVar": "workflow"
            }
          ]
        }
      ]
    },
    
    {
      "id": "reschedule-appointment",
      "name": "Reschedule Existing Appointment",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["reschedule", "change appointment", "different time", "move appointment"]
        }
      ],
      "actions": [
        {
          "type": "appointment_workflow_start",
          "config": { "isReschedule": true },
          "outputVar": "workflow"
        }
      ]
    }
  ],
  
  "fallback": {
    "id": "default-rag",
    "name": "General Knowledge Search",
    "actions": [
      {
        "type": "rag",
        "config": {
          "query": "{userInput}",
          "topK": 5,
          "similarityThreshold": 0.4
        }
      }
    ]
  }
}
```

## Step-by-Step Workflow Execution

### Step 1: Start Workflow
**User**: "I'd like to schedule an appointment"

**System**: Detects keyword, starts appointment workflow

```csharp
var response = await _appointmentWorkflowHandler.StartAppointmentCollectionAsync(
    userInput: "I'd like to schedule an appointment",
    currentState: null
);
```

**Response to User**:
```
?? Contact Information

To help us schedule your appointment, I'll need some contact information.

Please provide:
• Phone number (required)
• Email address (or just phone if you prefer)
```

---

### Step 2: Collect Contact Info
**User**: "My number is 555-0123 and email is john@example.com"

```csharp
var state = new AppointmentWorkflowStateDto
{
    PhoneNumber = "555-0123",
    EmailAddress = "john@example.com"
};
```

**System**: Validates and prompts for postal code

---

### Step 3: Show Postal Codes
**System**:
```
?? Select Your Service Area

Great! Now, which area do you want service in?

Available Postal Codes:
• 90210 - Beverly Hills, CA
• 90211 - Beverly Hills, CA
• 90212 - Beverly Hills, CA
• 10001 - Chelsea, NY
• 10002 - Lower East Side, NY

Just type the postal code you'd like!
```

**User**: "90210"

---

### Step 4: Process Postal Code & Get Counties

```csharp
var response = await _appointmentWorkflowHandler.ProcessPostalCodeSelectionAsync(
    postalCode: "90210",
    state: state
);
```

**System Checks**:
- Validates postal code exists
- Retrieves counties for that postal code
- If 1 county ? Skip to Step 5 (date/time)
- If 2+ counties ? Prompt for selection

---

### Step 5A: Multiple Counties - Prompt Selection

**System**:
```
??? Select Your County

We have multiple service areas in that postal code. 
Which county is yours?

• Los Angeles
• Kern
• Fresno

Type the county name
```

**User**: "Los Angeles"

```csharp
var response = await _appointmentWorkflowHandler.ProcessCountySelectionAsync(
    countyId: 1,  // Los Angeles county ID
    state: state
);
```

---

### Step 5B: Single County - Auto-Select

**System** (if only 1 county):
```
Great! I have you down for Los Angeles.

Now, when would you like to schedule your appointment?
```

---

### Step 6: Prompt for Date/Time

```csharp
var response = await _appointmentWorkflowHandler.PromptForDateTimeAsync(state);
```

**System**:
```
?? Schedule Your Appointment

Perfect! I have you down for Los Angeles.

Now, when would you like to schedule your appointment?

Please share your preferred:
• Date (e.g., "Next Tuesday", "March 15")
• Time (e.g., "10:00 AM", "afternoon", "morning")

Just let me know what works best for you!
```

**User**: "Next Tuesday morning, around 10am"

---

### Step 7: Submit to CRM

```csharp
var response = await _appointmentWorkflowHandler.SubmitWebLeadToCrmAsync(
    dateTimePreference: "Next Tuesday morning, around 10am",
    state: state,
    crmEndpoint: "https://your-crm.com/api/webleads"
);
```

**CRM Payload**:
```json
{
  "phoneNumber": "555-0123",
  "email": "john@example.com",
  "postalCode": "90210",
  "countyId": 1,
  "countyName": "Los Angeles",
  "dateTimePreference": "Next Tuesday morning, around 10am",
  "storeId": null,
  "submittedAt": "2025-05-27T14:30:00Z",
  "source": "WebChat"
}
```

**System Response**:
```
? Appointment Request Confirmed!

Thank you for scheduling an appointment with us!

Confirmation Details:
• Confirmation #: WEB-2025-05-27-001234
• Contact: 555-0123
• Service Area: Los Angeles (90210)
• Preferred Time: Next Tuesday morning, around 10am

We'll contact you shortly to confirm your appointment details.
```

---

## C# Implementation Integration

### 1. Register Handler

```csharp
// In AppModule.cs
public override void PreInitialize()
{
    IocManager.RegisterAssemblyByConvention(typeof(AppointmentWorkflowHandler).Assembly);
    
    // Ensure IAppointmentWorkflowHandler is available
    IocManager.Register<IAppointmentWorkflowHandler, AppointmentWorkflowHandler>(DependencyLifeStyle.Transient);
}
```

### 2. Inject into WebChatAgentExecutor

```csharp
public class WebChatAgentExecutor : vectorappAppServiceBase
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

### 3. Handle Workflow Actions

```csharp
public async Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt)
{
    try
    {
        // Step 1: Evaluate logic
        var logic = ParseAgentLogic(dataset.AgentLogic);
        var logicResult = await _logicEngine.EvaluateLogicAsync(logic, userPrompt);
        
        // Step 2: Check for appointment workflow
        foreach (var actionResult in logicResult.ActionResults)
        {
            if (actionResult.Action.Type == "appointment_workflow_start")
            {
                var response = await _appointmentWorkflowHandler.StartAppointmentCollectionAsync(
                    userPrompt,
                    null
                );
                
                return new WebChatAgentResponseDto
                {
                    Success = response.Success,
                    MessageText = response.MessageText,
                    NextAction = response.NextStep,
                    WorkflowState = JsonSerializer.Serialize(response.UpdatedState)
                };
            }
        }
        
        // Step 3: Fall back to RAG if no workflow match
        return await HandleRagAsync(dataset, userPrompt);
    }
    catch (Exception ex)
    {
        Logger.Error($"Error: {ex.Message}", ex);
        return new WebChatAgentResponseDto
        {
            Success = false,
            ErrorMessage = ex.Message
        };
    }
}
```

### 4. Configuration Settings

```json
// appsettings.json
{
  "Appointment": {
    "CrmWebLeadEndpoint": "https://your-crm.com/api/webleads",
    "CrmTimeout": 30,
    "RequirePhoneOrEmail": true,
    "AutoSelectSingleCounty": true
  }
}
```

---

## Frontend Integration (Razor Pages)

### Step 1: Create Chat Component

```html
@page "/chat"
@model ChatModel

<div class="chat-container">
    <div id="messages" class="messages">
        <!-- Messages displayed here -->
    </div>
    
    <div id="workflow-step" class="workflow-step">
        <!-- Dynamic workflow steps -->
    </div>
    
    <div class="input-area">
        <input type="text" id="message-input" placeholder="Type your message..." />
        <button onclick="sendMessage()">Send</button>
    </div>
</div>

@section Scripts {
    <script>
    let workflowState = null;
    
    async function sendMessage() {
        const message = document.getElementById('message-input').value;
        
        try {
            const response = await fetch('/api/chat/message', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    message: message,
                    workflowState: workflowState
                })
            });
            
            const result = await response.json();
            
            // Update workflow state
            if (result.workflowState) {
                workflowState = JSON.parse(result.workflowState);
            }
            
            // Display message
            displayMessage(result.messageText);
            
            // Show next step UI if needed
            if (result.nextAction === 'collect_contact_info') {
                showContactInfoForm();
            } else if (result.nextAction === 'collect_postal_code') {
                showPostalCodeSelector(result.availableOptions);
            } else if (result.nextAction === 'collect_county') {
                showCountySelector(result.availableOptions);
            } else if (result.nextAction === 'collect_date_time') {
                showDateTimeForm();
            }
        } catch (error) {
            console.error('Error:', error);
        }
    }
    
    function showContactInfoForm() {
        const form = `
            <div class="workflow-form">
                <input type="tel" id="phone" placeholder="Phone number" />
                <input type="email" id="email" placeholder="Email address" />
                <button onclick="submitContactInfo()">Continue</button>
            </div>
        `;
        document.getElementById('workflow-step').innerHTML = form;
    }
    
    function submitContactInfo() {
        const phone = document.getElementById('phone').value;
        const email = document.getElementById('email').value;
        
        if (!phone && !email) {
            alert('Please provide phone or email');
            return;
        }
        
        workflowState.phoneNumber = phone;
        workflowState.emailAddress = email;
        sendMessage();
    }
    
    // Similar functions for other steps...
    </script>
}
```

### Step 2: Create API Endpoint

```csharp
[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
    private readonly IWebChatAgentExecutor _webChatAgentExecutor;
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    
    [HttpPost("message")]
    public async Task<IActionResult> SendMessage([FromBody] ChatMessageRequest request)
    {
        var dataset = await _datasetRepository.GetAsync(request.DatasetId);
        
        var response = await _webChatAgentExecutor.ExecuteAsync(
            dataset,
            request.Message
        );
        
        return Ok(response);
    }
}

public class ChatMessageRequest
{
    public Guid DatasetId { get; set; }
    public string Message { get; set; }
    public string WorkflowState { get; set; }
}
```

---

## Testing

### Test Case 1: Complete Workflow
```
Input: "Can I schedule an appointment?"
Expected: Appointment workflow starts

Input: "555-0123, john@example.com"
Expected: Postal code options shown

Input: "90210"
Expected: County selection (if multiple) or date/time prompt

Input: "Los Angeles"
Expected: Date/time prompt

Input: "Next Tuesday 10am"
Expected: Confirmation with ID
```

### Test Case 2: Auto-Select County
```
Input: "I want to book a visit"
Expected: Workflow starts

Input: "555-0123"
Expected: Postal code shown

Input: "91234" (only 1 county)
Expected: Skips county selection, shows date/time

Input: "Tomorrow afternoon"
Expected: Confirmation
```

### Test Case 3: Urgent Appointment
```
Input: "I need to schedule an urgent appointment"
Expected: Workflow starts with urgent message

Input: "555-0123"
Expected: Postal codes (prioritized for urgent handling)
```

---

## Summary

? **JSON Configuration**: Entire workflow defined in JSON  
? **Multi-Step Collection**: Phone/Email ? Postal Code ? County ? DateTime  
? **Smart Logic**: Auto-skips county if only one available  
? **CRM Integration**: Automatic submission with all collected data  
? **Confirmation**: Returns confirmation ID from CRM  
? **Error Handling**: Validates at each step  
? **Flexible UI**: Works with any frontend framework  
? **State Management**: Maintains workflow state across steps  
? **No Hard-Coded Logic**: Add new workflows via JSON config  

The entire appointment workflow is now declaratively configured and can be modified without touching C# code!

