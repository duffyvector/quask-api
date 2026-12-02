# Implementation Guide: Appointment Data Collection Feature

## Overview
This guide explains how to implement progressive field collection for appointment scheduling when the user triggers the appointment scheduling path.

## Current State vs. Desired State

### Current State ?
```
User: "I want to schedule an appointment"
?
Appointment path matched
?
ProcessAppointmentActionAsync() returns empty string
?
User sees: Nothing meaningful
```

### Desired State ?
```
User: "I want to schedule an appointment"
?
Appointment path matched
?
System prompts: "What is your full name?"
User: "John Smith"
?
System prompts: "What is your email?"
User: "john@example.com"
?
System prompts: "What is your phone number?"
[etc.]
?
System: "Perfect! Your appointment is scheduled for [date] at [time]"
Stored in ChatSession.AppointmentAttributes
```

---

## Step 1: Extend DTOs to Support Field Definitions

### File: `src\vectorapp.Application.Shared\Configuration\Dtos\WebChatAgentLogicDto.cs`

Add these new DTOs after the existing action config DTOs:

```csharp
/// <summary>
/// Represents a field to collect from the user
/// </summary>
public class FieldDefinitionDto
{
    /// <summary>
    /// Unique field identifier (e.g., "customerName", "customerEmail")
    /// </summary>
    [JsonPropertyName("fieldName")]
    public string FieldName { get; set; }

    /// <summary>
    /// Display name for UI (e.g., "Full Name")
    /// </summary>
    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; }

    /// <summary>
    /// Prompt to show user (e.g., "What is your full name?")
    /// </summary>
    [JsonPropertyName("prompt")]
    public string Prompt { get; set; }

    /// <summary>
    /// Data type: "string", "email", "phone", "date", "time", "select"
    /// </summary>
    [JsonPropertyName("dataType")]
    public string DataType { get; set; }

    /// <summary>
    /// Whether this field is required
    /// </summary>
    [JsonPropertyName("required")]
    public bool Required { get; set; } = true;

    /// <summary>
    /// Validation rules as JSON (stored as string for Swagger compatibility)
    /// Example: {"pattern": "^[\\d\\s\\-()\\+]+$", "minLength": 10, "maxLength": 20}
    /// </summary>
    [JsonPropertyName("validation")]
    public string Validation { get; set; }

    /// <summary>
    /// For "select" dataType: allowed values
    /// Stored as JSON array string for Swagger compatibility
    /// </summary>
    [JsonPropertyName("allowedValues")]
    public string AllowedValues { get; set; }

    /// <summary>
    /// Error message shown when validation fails
    /// </summary>
    [JsonPropertyName("errorMessage")]
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Order in which fields are collected
    /// </summary>
    [JsonPropertyName("order")]
    public int Order { get; set; } = 0;
}

/// <summary>
/// Enhanced appointment action configuration with field collection
/// </summary>
public class EnhancedAppointmentActionConfigDto
{
    /// <summary>
    /// Step in appointment flow: "start", "collectData", "confirmBooking", "complete"
    /// </summary>
    [JsonPropertyName("step")]
    public string Step { get; set; } = "start";

    /// <summary>
    /// Initial message to display
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; set; }

    /// <summary>
    /// Fields to collect from user (stored as JSON array string)
    /// </summary>
    [JsonPropertyName("requiredFields")]
    public string RequiredFields { get; set; }

    /// <summary>
    /// Confirmation message template (can use {fieldName} placeholders)
    /// </summary>
    [JsonPropertyName("confirmationMessageTemplate")]
    public string ConfirmationMessageTemplate { get; set; }

    /// <summary>
    /// Maximum retries on validation failure per field
    /// </summary>
    [JsonPropertyName("maxValidationRetries")]
    public int MaxValidationRetries { get; set; } = 3;

    /// <summary>
    /// Whether to allow skipping optional fields
    /// </summary>
    [JsonPropertyName("allowSkipOptionalFields")]
    public bool AllowSkipOptionalFields { get; set; } = true;
}
```

---

## Step 2: Update ProcessAppointmentActionAsync

### File: `src\vectorapp.Application\Configuration\Agents\WebChatAgentExecutorV2.cs`

Replace the existing stub:

```csharp
/// <summary>
/// Processes an appointment action by collecting required fields from the user
/// </summary>
private async Task<string> ProcessAppointmentActionAsync(ActionExecutionResult actionResult)
{
    if (!actionResult.Success || actionResult.Result == null)
        return string.Empty;

    var config = actionResult.Result as AppointmentActionConfigDto ?? new AppointmentActionConfigDto();
    
    // For now, return a simple appointment prompt
    // This will be enhanced later to support progressive field collection
    var response = new StringBuilder();
    response.AppendLine("?? **Let's Schedule Your Appointment!**");
    response.AppendLine();
    response.AppendLine("I'd be happy to help you schedule an appointment. To get started, please provide:");
    response.AppendLine("- Your full name");
    response.AppendLine("- Email address");
    response.AppendLine("- Phone number");
    response.AppendLine("- Preferred date");
    response.AppendLine("- Preferred time (Morning, Afternoon, or Evening)");
    response.AppendLine();
    response.AppendLine("You can share this information in your next message, or I can ask for each item one by one. What works best for you?");

    return response.ToString();
}
```

---

## Step 3: Create AppointmentDataCollector Service

### File: `src\vectorapp.Application\Configuration\Agents\AppointmentDataCollector.cs` (New File)

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Dependency;
using Castle.Core.Logging;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Service for collecting and validating appointment data from user responses
/// </summary>
public interface IAppointmentDataCollector : ITransientDependency
{
    /// <summary>
    /// Generates the next prompt for field collection
    /// </summary>
    string GetNextFieldPrompt(List<FieldDefinitionDto> fields, Dictionary<string, string> collectedData);

    /// <summary>
    /// Validates user input against field definition
    /// </summary>
    (bool IsValid, string ErrorMessage) ValidateFieldInput(string userInput, FieldDefinitionDto field);

    /// <summary>
    /// Stores collected field value
    /// </summary>
    void StoreFieldValue(string fieldName, string value, Dictionary<string, string> collectedData);

    /// <summary>
    /// Checks if all required fields have been collected
    /// </summary>
    bool AreAllFieldsCollected(List<FieldDefinitionDto> fields, Dictionary<string, string> collectedData);

    /// <summary>
    /// Generates confirmation message from collected data
    /// </summary>
    string GenerateConfirmationMessage(Dictionary<string, string> collectedData, string templateMessage);
}

public class AppointmentDataCollector : IAppointmentDataCollector
{
    public ILogger Logger { get; set; } = NullLogger.Instance;

    public string GetNextFieldPrompt(List<FieldDefinitionDto> fields, Dictionary<string, string> collectedData)
    {
        // Find the first uncollected field
        var nextField = fields
            .OrderBy(f => f.Order)
            .FirstOrDefault(f => !collectedData.ContainsKey(f.FieldName));

        if (nextField == null)
            return string.Empty;

        var prompt = nextField.Prompt;
        if (!string.IsNullOrEmpty(nextField.AllowedValues))
        {
            try
            {
                var options = JsonSerializer.Deserialize<List<string>>(nextField.AllowedValues);
                if (options?.Count > 0)
                {
                    prompt += " (" + string.Join(" / ", options) + ")";
                }
            }
            catch
            {
                // Ignore parsing errors
            }
        }

        return prompt;
    }

    public (bool IsValid, string ErrorMessage) ValidateFieldInput(string userInput, FieldDefinitionDto field)
    {
        if (string.IsNullOrWhiteSpace(userInput))
        {
            if (field.Required)
            {
                return (false, $"{field.DisplayName} is required. {field.ErrorMessage ?? "Please provide a value."}");
            }
            return (true, string.Empty);
        }

        var dataType = field.DataType?.ToLower() ?? "string";

        return dataType switch
        {
            "email" => ValidateEmail(userInput, field),
            "phone" => ValidatePhone(userInput, field),
            "date" => ValidateDate(userInput, field),
            "time" => ValidateTime(userInput, field),
            "select" => ValidateSelect(userInput, field),
            "string" => ValidateString(userInput, field),
            _ => (true, string.Empty)
        };
    }

    public void StoreFieldValue(string fieldName, string value, Dictionary<string, string> collectedData)
    {
        collectedData[fieldName] = value;
    }

    public bool AreAllFieldsCollected(List<FieldDefinitionDto> fields, Dictionary<string, string> collectedData)
    {
        return fields
            .Where(f => f.Required)
            .All(f => collectedData.ContainsKey(f.FieldName));
    }

    public string GenerateConfirmationMessage(Dictionary<string, string> collectedData, string templateMessage)
    {
        var message = templateMessage ?? "Thank you! Here's a summary of your appointment request:\n\n";

        foreach (var kvp in collectedData)
        {
            message = message.Replace($"{{{kvp.Key}}}", kvp.Value);
        }

        return message;
    }

    private (bool IsValid, string ErrorMessage) ValidateEmail(string input, FieldDefinitionDto field)
    {
        var emailPattern = @"^[^\s@]+@[^\s@]+\.[^\s@]+$";
        if (!System.Text.RegularExpressions.Regex.IsMatch(input, emailPattern))
        {
            return (false, field.ErrorMessage ?? "Please enter a valid email address.");
        }
        return (true, string.Empty);
    }

    private (bool IsValid, string ErrorMessage) ValidatePhone(string input, FieldDefinitionDto field)
    {
        var phonePattern = @"^\d{10,}$|^[\+\d\s\-\(\)]+$";
        if (!System.Text.RegularExpressions.Regex.IsMatch(input, phonePattern))
        {
            return (false, field.ErrorMessage ?? "Please enter a valid phone number.");
        }
        return (true, string.Empty);
    }

    private (bool IsValid, string ErrorMessage) ValidateDate(string input, FieldDefinitionDto field)
    {
        if (DateTime.TryParse(input, out var date))
        {
            if (date.Date < DateTime.Today)
            {
                return (false, "Please select a future date.");
            }
            return (true, string.Empty);
        }
        return (false, field.ErrorMessage ?? "Please enter a valid date (e.g., 12/25/2024).");
    }

    private (bool IsValid, string ErrorMessage) ValidateTime(string input, FieldDefinitionDto field)
    {
        var validTimes = new[] { "morning", "afternoon", "evening" };
        if (validTimes.Contains(input.ToLower()))
        {
            return (true, string.Empty);
        }
        return (false, field.ErrorMessage ?? "Please select: Morning, Afternoon, or Evening.");
    }

    private (bool IsValid, string ErrorMessage) ValidateSelect(string input, FieldDefinitionDto field)
    {
        if (string.IsNullOrEmpty(field.AllowedValues))
            return (true, string.Empty);

        try
        {
            var options = JsonSerializer.Deserialize<List<string>>(field.AllowedValues);
            if (options?.Any(o => o.Equals(input, StringComparison.OrdinalIgnoreCase)) == true)
            {
                return (true, string.Empty);
            }
        }
        catch
        {
            // Ignore parsing errors
        }

        return (false, field.ErrorMessage ?? $"Please select from the available options.");
    }

    private (bool IsValid, string ErrorMessage) ValidateString(string input, FieldDefinitionDto field)
    {
        if (string.IsNullOrEmpty(field.Validation))
            return (true, string.Empty);

        try
        {
            var validation = JsonSerializer.Deserialize<Dictionary<string, object>>(field.Validation);

            if (validation?.TryGetValue("minLength", out var minObj) == true 
                && int.TryParse(minObj?.ToString(), out var minLength) 
                && input.Length < minLength)
            {
                return (false, field.ErrorMessage ?? $"Please enter at least {minLength} characters.");
            }

            if (validation?.TryGetValue("maxLength", out var maxObj) == true 
                && int.TryParse(maxObj?.ToString(), out var maxLength) 
                && input.Length > maxLength)
            {
                return (false, field.ErrorMessage ?? $"Please enter no more than {maxLength} characters.");
            }

            if (validation?.TryGetValue("pattern", out var patternObj) == true)
            {
                var pattern = patternObj?.ToString();
                if (!string.IsNullOrEmpty(pattern) 
                    && !System.Text.RegularExpressions.Regex.IsMatch(input, pattern))
                {
                    return (false, field.ErrorMessage ?? "Invalid format.");
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error validating string field: {ex.Message}");
        }

        return (true, string.Empty);
    }
}
```

---

## Step 4: Updated JSON Configuration with Field Definitions

Use this enhanced JSON format in your Dataset:

```json
{
  "version": "1.0",
  "name": "Window World Multi-Path Agent",
  "paths": {
    "appointmentScheduling": {
      "id": "appointmentPath",
      "name": "Appointment Scheduling",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": "[\"schedule\", \"appointment\", \"book\", \"reserve\", \"meeting\", \"consultation\"]"
        }
      ],
      "actions": [
        {
          "type": "appointment",
          "config": "{\"step\": \"start\", \"message\": \"I'd be happy to help you schedule an appointment!\", \"requiredFields\": \"[{\\\"fieldName\\\": \\\"customerName\\\", \\\"displayName\\\": \\\"Full Name\\\", \\\"prompt\\\": \\\"What is your full name?\\\", \\\"dataType\\\": \\\"string\\\", \\\"required\\\": true, \\\"validation\\\": \\\"{\\\\\\\"minLength\\\\\\\": 2, \\\\\\\"maxLength\\\\\\\": 100}\\\", \\\"order\\\": 1}, {\\\"fieldName\\\": \\\"customerEmail\\\", \\\"displayName\\\": \\\"Email Address\\\", \\\"prompt\\\": \\\"What is your email address?\\\", \\\"dataType\\\": \\\"email\\\", \\\"required\\\": true, \\\"order\\\": 2}, {\\\"fieldName\\\": \\\"customerPhone\\\", \\\"displayName\\\": \\\"Phone Number\\\", \\\"prompt\\\": \\\"What is your phone number?\\\", \\\"dataType\\\": \\\"phone\\\", \\\"required\\\": true, \\\"order\\\": 3}, {\\\"fieldName\\\": \\\"preferredDate\\\", \\\"displayName\\\": \\\"Preferred Date\\\", \\\"prompt\\\": \\\"What date works best for you?\\\", \\\"dataType\\\": \\\"date\\\", \\\"required\\\": true, \\\"order\\\": 4}, {\\\"fieldName\\\": \\\"preferredTime\\\", \\\"displayName\\\": \\\"Preferred Time\\\", \\\"prompt\\\": \\\"What time would you prefer?\\\", \\\"dataType\\\": \\\"select\\\", \\\"required\\\": true, \\\"allowedValues\\\": \\\"[\\\\\\\"Morning\\\\\\\", \\\\\\\"Afternoon\\\\\\\", \\\\\\\"Evening\\\\\\\"]\\\", \\\"order\\\": 5}]\", \"confirmationMessageTemplate\": \"Perfect! Your appointment has been scheduled for {preferredDate} at {preferredTime}. We'll send a confirmation to {customerEmail}.\"}",
          "stopOnError": false
        }
      ]
    }
  }
}
```

---

## Step 5: Update ChatSession Entity

### File: `src\vectorapp.Core\Chat\ChatSession.cs`

Ensure it has a field to store appointment data:

```csharp
/// <summary>
/// Collected appointment data (serialized JSON)
/// </summary>
public string AppointmentAttributes { get; set; }

/// <summary>
/// Collected form fields (serialized JSON)
/// </summary>
public string CollectedFields { get; set; }
```

---

## Step 6: Integration in WebChatAgentExecutorV2

Update the constructor to inject the collector:

```csharp
private readonly IAppointmentDataCollector _appointmentDataCollector;

public WebChatAgentExecutorV2(
    IRepository<Dataset, Guid> datasetRepository,
    IKnowledgeChunksAppService knowledgeChunksAppService,
    IAppConfigurationAccessor appConfigurationAccessor,
    IAppointmentLocationService appointmentLocationService,
    IWebChatLogicEngine logicEngine,
    IAppointmentDataCollector appointmentDataCollector)  // Add this
{
    _datasetRepository = datasetRepository;
    _knowledgeChunksAppService = knowledgeChunksAppService;
    _appConfiguration = appConfigurationAccessor.Configuration;
    _appointmentLocationService = appointmentLocationService;
    _logicEngine = logicEngine;
    _appointmentDataCollector = appointmentDataCollector;
}
```

---

## Testing Checklist

- [ ] JSON configuration parses correctly
- [ ] Path conditions evaluate correctly
- [ ] Appointment action triggers
- [ ] Field definitions deserialize
- [ ] Validation logic works for each field type
- [ ] Collected data stores in ChatSession
- [ ] Confirmation message displays correctly

---

## Benefits of This Approach

? Progressive field collection (one field per message)
? Real-time validation with error feedback
? Configurable field definitions via JSON
? Type-safe validation (email, phone, date, etc.)
? Reusable service for other forms
? Easy to extend with new field types
? Backward compatible with existing configuration

---

## Next Phases

### Phase 2: Frontend Integration
- Angular components for progressive prompts
- Form validation in UI
- Better error display

### Phase 3: Appointment Storage
- Store appointment in calendar system
- Send confirmation emails
- CRM integration

### Phase 4: Template Engine
- Response templates with variables
- Multi-language support
- Rich text formatting
