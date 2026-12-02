# Appointment Workflow Action Handlers - Implementation Guide

## Overview

This guide shows how to create and register custom action handlers for the appointment workflow declarative logic system.

## Action Types

### 1. `appointment_workflow_start`
Initiates the appointment collection workflow.

**JSON Config**:
```json
{
  "type": "appointment_workflow_start",
  "config": {
    "step": "contact_info",
    "urgent": false,
    "isReschedule": false,
    "preferredTimeframe": "flexible"
  },
  "outputVar": "workflow"
}
```

**Implementation**:
```csharp
private async Task<ActionExecutionResult> ExecuteAppointmentWorkflowStartAsync(
    ActionDto action, 
    Dictionary<string, object> variables, 
    IAppointmentWorkflowHandler handler)
{
    var config = DeserializeConfig<AppointmentWorkflowStartConfigDto>(action.Config);
    
    var state = new AppointmentWorkflowStateDto
    {
        CurrentStep = config.Step ?? "contact_info"
    };
    
    if (config.Urgent)
    {
        state.IsUrgent = true;
    }
    
    if (config.IsReschedule)
    {
        state.IsReschedule = true;
    }
    
    var userInput = variables.TryGetValue("userInput", out var input) 
        ? input?.ToString() ?? string.Empty 
        : string.Empty;
    
    var response = await handler.StartAppointmentCollectionAsync(userInput, state);
    
    return new ActionExecutionResult
    {
        Success = response.Success,
        Result = new
        {
            response.MessageText,
            response.UpdatedState,
            response.NextStep
        }
    };
}
```

---

### 2. `appointment_collect_contact_info`
Collects phone number and/or email.

**JSON Config**:
```json
{
  "type": "appointment_collect_contact_info",
  "config": {
    "required": "phone_or_email",
    "allowBoth": true,
    "prompt": "Please provide your contact information"
  },
  "inputVar": "workflowState",
  "outputVar": "contactInfoCollected"
}
```

**Implementation**:
```csharp
private async Task<ActionExecutionResult> ExecuteCollectContactInfoAsync(
    ActionDto action,
    Dictionary<string, object> variables)
{
    var config = DeserializeConfig<ContactInfoCollectionConfigDto>(action.Config);
    var state = ExtractState<AppointmentWorkflowStateDto>(variables, action.InputVar);
    
    // Extract phone and email from user input
    var userInput = variables["userInput"]?.ToString() ?? string.Empty;
    var (phone, email) = ExtractContactInfo(userInput);
    
    if (string.IsNullOrEmpty(phone) && string.IsNullOrEmpty(email))
    {
        return new ActionExecutionResult
        {
            Success = false,
            ErrorMessage = "Please provide at least a phone number or email address"
        };
    }
    
    state.PhoneNumber = phone ?? state.PhoneNumber;
    state.EmailAddress = email ?? state.EmailAddress;
    state.CurrentStep = "postal_code";
    
    variables[action.OutputVar] = state;
    
    return new ActionExecutionResult
    {
        Success = true,
        Result = state
    };
}

private (string phone, string email) ExtractContactInfo(string input)
{
    string phone = null;
    string email = null;
    
    // Simple extraction - use regex for production
    var parts = input.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
    
    foreach (var part in parts)
    {
        if (part.Contains("@"))
            email = part.Trim();
        else if (System.Text.RegularExpressions.Regex.IsMatch(part, @"\d{3}[-.]?\d{3}[-.]?\d{4}"))
            phone = part.Trim();
    }
    
    return (phone, email);
}
```

---

### 3. `appointment_prompt_postal_code`
Shows available postal codes.

**JSON Config**:
```json
{
  "type": "appointment_prompt_postal_code",
  "config": {
    "showMap": false,
    "sortBy": "code"
  },
  "inputVar": "workflowState",
  "outputVar": "postalCodeOptions"
}
```

**Implementation**:
```csharp
private async Task<ActionExecutionResult> ExecutePromptPostalCodeAsync(
    ActionDto action,
    Dictionary<string, object> variables,
    IAppointmentWorkflowHandler handler)
{
    var state = ExtractState<AppointmentWorkflowStateDto>(variables, action.InputVar);
    
    var response = await handler.PromptForPostalCodeAsync(state);
    
    variables[action.OutputVar] = response.AvailableOptions;
    variables["postalCodePrompt"] = response.MessageText;
    
    return new ActionExecutionResult
    {
        Success = response.Success,
        Result = new
        {
            MessageText = response.MessageText,
            AvailablePostalCodes = response.AvailableOptions,
            NextStep = response.NextStep
        }
    };
}
```

---

### 4. `appointment_process_postal_code`
Processes postal code selection and retrieves counties.

**JSON Config**:
```json
{
  "type": "appointment_process_postal_code",
  "config": {
    "requireValidation": true,
    "autoSelectSingleCounty": true
  },
  "inputVar": "workflowState",
  "outputVar": "countyData"
}
```

**Implementation**:
```csharp
private async Task<ActionExecutionResult> ExecuteProcessPostalCodeAsync(
    ActionDto action,
    Dictionary<string, object> variables,
    IAppointmentWorkflowHandler handler)
{
    var config = DeserializeConfig<ProcessPostalCodeConfigDto>(action.Config);
    var state = ExtractState<AppointmentWorkflowStateDto>(variables, action.InputVar);
    
    // Get postal code from user input
    var userInput = variables["userInput"]?.ToString() ?? string.Empty;
    var postalCode = ExtractPostalCode(userInput);
    
    if (string.IsNullOrEmpty(postalCode))
    {
        return new ActionExecutionResult
        {
            Success = false,
            ErrorMessage = "Please provide a valid postal code"
        };
    }
    
    var response = await handler.ProcessPostalCodeSelectionAsync(postalCode, state);
    
    if (config.AutoSelectSingleCounty && response.UpdatedState.CountyId.HasValue)
    {
        // If only one county, it was auto-selected
        state.CurrentStep = "date_time";
    }
    else if (response.UpdatedState.AvailableCounties.Count > 1)
    {
        state.CurrentStep = "county";
    }
    
    variables[action.OutputVar] = response.UpdatedState;
    
    return new ActionExecutionResult
    {
        Success = response.Success,
        Result = new
        {
            response.MessageText,
            response.UpdatedState,
            response.NextStep
        }
    };
}

private string ExtractPostalCode(string input)
{
    // Extract 5-digit postal code
    var match = System.Text.RegularExpressions.Regex.Match(input, @"\b\d{5}\b");
    return match.Success ? match.Value : null;
}
```

---

### 5. `appointment_prompt_county`
Prompts for county selection (if multiple counties).

**JSON Config**:
```json
{
  "type": "appointment_prompt_county",
  "config": {
    "format": "list",
    "allowMultipleSelection": false
  },
  "inputVar": "countyData",
  "outputVar": "countyPrompt"
}
```

**Implementation**:
```csharp
private async Task<ActionExecutionResult> ExecutePromptCountyAsync(
    ActionDto action,
    Dictionary<string, object> variables,
    IAppointmentWorkflowHandler handler)
{
    var state = ExtractState<AppointmentWorkflowStateDto>(variables, action.InputVar);
    
    if (state.AvailableCounties == null || state.AvailableCounties.Count == 0)
    {
        return new ActionExecutionResult
        {
            Success = false,
            ErrorMessage = "No counties available for selection"
        };
    }
    
    if (state.AvailableCounties.Count == 1)
    {
        // Auto-select single county
        state.CountyId = state.AvailableCounties[0].Id;
        state.CountyName = state.AvailableCounties[0].Name;
        state.CurrentStep = "date_time";
        
        return new ActionExecutionResult
        {
            Success = true,
            Result = new { MessageText = $"Selected: {state.CountyName}" }
        };
    }
    
    var response = await handler.PromptForCountyAsync(state.AvailableCounties, state);
    
    variables[action.OutputVar] = response.MessageText;
    variables["countyOptions"] = response.AvailableOptions;
    
    return new ActionExecutionResult
    {
        Success = response.Success,
        Result = response
    };
}
```

---

### 6. `appointment_process_county`
Processes county selection.

**JSON Config**:
```json
{
  "type": "appointment_process_county",
  "config": {
    "requireValidation": true
  },
  "inputVar": "workflowState",
  "outputVar": "updatedState"
}
```

**Implementation**:
```csharp
private async Task<ActionExecutionResult> ExecuteProcessCountyAsync(
    ActionDto action,
    Dictionary<string, object> variables,
    IAppointmentWorkflowHandler handler)
{
    var state = ExtractState<AppointmentWorkflowStateDto>(variables, action.InputVar);
    
    // Extract county ID or name from user input
    var userInput = variables["userInput"]?.ToString() ?? string.Empty;
    var (countyId, countyName) = ExtractCountySelection(userInput, state.AvailableCounties);
    
    if (!countyId.HasValue)
    {
        return new ActionExecutionResult
        {
            Success = false,
            ErrorMessage = "Please select a valid county"
        };
    }
    
    var response = await handler.ProcessCountySelectionAsync(countyId.Value, state);
    
    variables[action.OutputVar] = response.UpdatedState;
    
    return new ActionExecutionResult
    {
        Success = response.Success,
        Result = response.UpdatedState
    };
}

private (int? countyId, string countyName) ExtractCountySelection(
    string input, 
    List<CountyDto> availableCounties)
{
    var inputLower = input.ToLower().Trim();
    
    // Try exact match
    var county = availableCounties.FirstOrDefault(c => 
        c.Name.Equals(inputLower, StringComparison.OrdinalIgnoreCase));
    
    if (county != null)
        return (county.Id, county.Name);
    
    // Try partial match
    county = availableCounties.FirstOrDefault(c => 
        c.Name.Contains(inputLower, StringComparison.OrdinalIgnoreCase));
    
    if (county != null)
        return (county.Id, county.Name);
    
    return (null, null);
}
```

---

### 7. `appointment_prompt_datetime`
Prompts for date and time preferences.

**JSON Config**:
```json
{
  "type": "appointment_prompt_datetime",
  "config": {
    "format": "flexible",
    "allowCustom": true,
    "suggestedTimes": [
      "9:00 AM",
      "12:00 PM",
      "3:00 PM"
    ]
  },
  "inputVar": "workflowState",
  "outputVar": "datetimePrompt"
}
```

**Implementation**:
```csharp
private async Task<ActionExecutionResult> ExecutePromptDateTimeAsync(
    ActionDto action,
    Dictionary<string, object> variables,
    IAppointmentWorkflowHandler handler)
{
    var state = ExtractState<AppointmentWorkflowStateDto>(variables, action.InputVar);
    
    var response = await handler.PromptForDateTimeAsync(state);
    
    variables[action.OutputVar] = response.MessageText;
    
    return new ActionExecutionResult
    {
        Success = response.Success,
        Result = new
        {
            response.MessageText,
            response.NextStep
        }
    };
}
```

---

### 8. `appointment_submit_crm`
Submits collected data to CRM endpoint.

**JSON Config**:
```json
{
  "type": "appointment_submit_crm",
  "config": {
    "endpoint": "https://your-crm.com/api/webleads",
    "timeout": 30,
    "retryOnFailure": true,
    "maxRetries": 3
  },
  "inputVar": "workflowState",
  "outputVar": "crmConfirmation"
}
```

**Implementation**:
```csharp
private async Task<ActionExecutionResult> ExecuteSubmitCrmAsync(
    ActionDto action,
    Dictionary<string, object> variables,
    IAppointmentWorkflowHandler handler)
{
    var config = DeserializeConfig<SubmitCrmConfigDto>(action.Config);
    var state = ExtractState<AppointmentWorkflowStateDto>(variables, action.InputVar);
    
    // Get date/time preference from user input
    var userInput = variables["userInput"]?.ToString() ?? string.Empty;
    var dateTimePreference = ExtractDateTimePreference(userInput);
    
    if (string.IsNullOrEmpty(dateTimePreference))
    {
        return new ActionExecutionResult
        {
            Success = false,
            ErrorMessage = "Please provide a date and time preference"
        };
    }
    
    var response = await handler.SubmitWebLeadToCrmAsync(
        dateTimePreference,
        state,
        config.Endpoint
    );
    
    variables[action.OutputVar] = response;
    
    return new ActionExecutionResult
    {
        Success = response.Success,
        Result = new
        {
            response.ConfirmationId,
            response.MessageText,
            response.UpdatedState
        }
    };
}

private string ExtractDateTimePreference(string input)
{
    // In production, use more sophisticated parsing
    return string.IsNullOrWhiteSpace(input) ? null : input.Trim();
}
```

---

## Helper Classes

```csharp
public class AppointmentWorkflowStartConfigDto
{
    public string Step { get; set; } = "contact_info";
    public bool Urgent { get; set; }
    public bool IsReschedule { get; set; }
    public string PreferredTimeframe { get; set; } = "flexible";
    public string Message { get; set; }
}

public class ContactInfoCollectionConfigDto
{
    public string Required { get; set; } = "phone_or_email";
    public bool AllowBoth { get; set; } = true;
    public string Prompt { get; set; }
}

public class ProcessPostalCodeConfigDto
{
    public bool RequireValidation { get; set; } = true;
    public bool AutoSelectSingleCounty { get; set; } = true;
}

public class SubmitCrmConfigDto
{
    public string Endpoint { get; set; }
    public int Timeout { get; set; } = 30;
    public bool RetryOnFailure { get; set; } = false;
    public int MaxRetries { get; set; } = 1;
}
```

---

## Integration with WebChatLogicEngine

```csharp
public class WebChatLogicEngine : IWebChatLogicEngine
{
    private readonly IAppointmentWorkflowHandler _appointmentWorkflowHandler;
    
    public async Task<ActionExecutionResult> ExecuteActionAsync(
        ActionDto action,
        Dictionary<string, object> variables,
        object actionHandler)
    {
        var actionType = action.Type?.ToLower() ?? "rag";
        
        return actionType switch
        {
            "appointment_workflow_start" => 
                await ExecuteAppointmentWorkflowStartAsync(action, variables, _appointmentWorkflowHandler),
            
            "appointment_collect_contact_info" => 
                await ExecuteCollectContactInfoAsync(action, variables),
            
            "appointment_prompt_postal_code" => 
                await ExecutePromptPostalCodeAsync(action, variables, _appointmentWorkflowHandler),
            
            "appointment_process_postal_code" => 
                await ExecuteProcessPostalCodeAsync(action, variables, _appointmentWorkflowHandler),
            
            "appointment_prompt_county" => 
                await ExecutePromptCountyAsync(action, variables, _appointmentWorkflowHandler),
            
            "appointment_process_county" => 
                await ExecuteProcessCountyAsync(action, variables, _appointmentWorkflowHandler),
            
            "appointment_prompt_datetime" => 
                await ExecutePromptDateTimeAsync(action, variables, _appointmentWorkflowHandler),
            
            "appointment_submit_crm" => 
                await ExecuteSubmitCrmAsync(action, variables, _appointmentWorkflowHandler),
            
            _ => new ActionExecutionResult 
            { 
                Success = false, 
                ErrorMessage = $"Unknown action type: {actionType}" 
            }
        };
    }
}
```

---

## Summary

? All actions are modular and testable  
? Each action extracts required data and validates  
? State is passed through and updated at each step  
? Error handling at each step prevents invalid data  
? Easy to add new action types  
? Easy to modify existing handlers  
? Extensible for custom requirements  

