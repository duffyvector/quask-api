# Metadata-Driven Field Collection Implementation Guide

## Architecture Overview

Instead of appointment-specific logic, we'll build a **generic field collection engine** that works for ANY agent and ANY fields defined in AgentLogic JSON.

```
Agent Logic JSON (Configuration)
??? Define what fields to collect
??? Define validation rules
??? Define storage location

?

Generic Field Collection Engine
??? Read field definitions from config
??? Generate prompts progressively
??? Validate inputs
??? Store in ChatSession (agent-agnostic)

?

ChatSession (Extensible Storage)
??? AppointmentAttributes (Appointment agent)
??? SurveyAttributes (Survey agent)
??? LeadAttributes (Lead capture agent)
??? [Custom agent attributes]
```

---

## Step 1: Extend DTOs for Generic Field Collection

### File: `src\vectorapp.Application.Shared\Configuration\Dtos\WebChatAgentLogicDto.cs`

Add generic field collection DTOs:

```csharp
/// <summary>
/// Generic field definition for any agent to collect data
/// </summary>
public class FieldDefinitionDto
{
    /// <summary>
    /// Unique field identifier within the agent (e.g., "customerName", "surveyRating")
    /// Used as key when storing in ChatSession attributes
    /// </summary>
    [JsonPropertyName("fieldName")]
    public string FieldName { get; set; }

    /// <summary>
    /// Display name for UI (e.g., "Full Name", "Satisfaction Rating")
    /// </summary>
    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; }

    /// <summary>
    /// Prompt to show user (e.g., "What is your full name?")
    /// </summary>
    [JsonPropertyName("prompt")]
    public string Prompt { get; set; }

    /// <summary>
    /// Data type for validation and UI rendering:
    /// "string", "email", "phone", "date", "time", "select", "number", "boolean", "textarea"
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
    /// Example: "[\"Morning\", \"Afternoon\", \"Evening\"]"
    /// </summary>
    [JsonPropertyName("allowedValues")]
    public string AllowedValues { get; set; }

    /// <summary>
    /// Error message shown when validation fails
    /// </summary>
    [JsonPropertyName("errorMessage")]
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Order in which fields are collected (ascending)
    /// </summary>
    [JsonPropertyName("order")]
    public int Order { get; set; } = 0;

    /// <summary>
    /// Placeholder text for input fields
    /// </summary>
    [JsonPropertyName("placeholder")]
    public string Placeholder { get; set; }

    /// <summary>
    /// Help text shown below the field
    /// </summary>
    [JsonPropertyName("helpText")]
    public string HelpText { get; set; }

    /// <summary>
    /// For conditional display - only show if another field has this value
    /// Format: "fieldName:value" or null to always show
    /// </summary>
    [JsonPropertyName("showIfFieldValue")]
    public string ShowIfFieldValue { get; set; }
}

/// <summary>
/// Generic action configuration for collecting fields
/// Can be used by any agent that needs to gather user input
/// </summary>
public class FieldCollectionActionConfigDto
{
    /// <summary>
    /// Collection mode: "progressive" (one per turn), "batch" (all at once), "optional" (mixed)
    /// </summary>
    [JsonPropertyName("collectionMode")]
    public string CollectionMode { get; set; } = "progressive";

    /// <summary>
    /// Initial message/greeting when collection starts
    /// </summary>
    [JsonPropertyName("initialMessage")]
    public string InitialMessage { get; set; }

    /// <summary>
    /// Fields to collect from user (stored as JSON array string)
    /// </summary>
    [JsonPropertyName("fields")]
    public string Fields { get; set; }

    /// <summary>
    /// Storage location in ChatSession where collected data is stored
    /// Examples: "AppointmentAttributes", "SurveyAttributes", "LeadAttributes"
    /// </summary>
    [JsonPropertyName("storageKey")]
    public string StorageKey { get; set; } = "FormAttributes";

    /// <summary>
    /// Completion message template (can use {fieldName} placeholders)
    /// </summary>
    [JsonPropertyName("completionMessage")]
    public string CompletionMessage { get; set; }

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

    /// <summary>
    /// Whether to show summary before final confirmation
    /// </summary>
    [JsonPropertyName("showSummary")]
    public bool ShowSummary { get; set; } = true;

    /// <summary>
    /// Custom success callback action (e.g., "createAppointment", "submitLead")
    /// </summary>
    [JsonPropertyName("onCompletionAction")]
    public string OnCompletionAction { get; set; }
}
```

---

## Step 2: Create Generic Field Collection Service

### File: `src\vectorapp.Application\Configuration\Agents\FieldCollectionService.cs` (New)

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
/// Generic service for collecting and validating user input fields
/// Used by any agent that needs to gather structured data from users
/// This is metadata-driven and agent-agnostic
/// </summary>
public interface IFieldCollectionService : ITransientDependency
{
    /// <summary>
    /// Gets the next field that needs to be collected
    /// </summary>
    FieldDefinitionDto GetNextField(List<FieldDefinitionDto> fields, Dictionary<string, string> collectedData, Dictionary<string, string> allSessionData = null);

    /// <summary>
    /// Generates a prompt for the next uncollected field
    /// </summary>
    string GetNextFieldPrompt(List<FieldDefinitionDto> fields, Dictionary<string, string> collectedData, Dictionary<string, string> allSessionData = null);

    /// <summary>
    /// Validates user input against a field definition
    /// </summary>
    (bool IsValid, string ErrorMessage) ValidateFieldInput(string userInput, FieldDefinitionDto field);

    /// <summary>
    /// Stores a collected field value
    /// </summary>
    void StoreFieldValue(string fieldName, string value, Dictionary<string, string> collectedData);

    /// <summary>
    /// Checks if all required fields have been collected
    /// </summary>
    bool AreAllFieldsCollected(List<FieldDefinitionDto> fields, Dictionary<string, string> collectedData);

    /// <summary>
    /// Generates a completion message from collected data
    /// </summary>
    string GenerateCompletionMessage(Dictionary<string, string> collectedData, string templateMessage, List<FieldDefinitionDto> fields);

    /// <summary>
    /// Generates a summary of collected data
    /// </summary>
    string GenerateSummary(Dictionary<string, string> collectedData, List<FieldDefinitionDto> fields);

    /// <summary>
    /// Deserializes field definitions from JSON string
    /// </summary>
    List<FieldDefinitionDto> DeserializeFields(string fieldsJson);

    /// <summary>
    /// Determines if a field should be shown based on conditional logic
    /// </summary>
    bool ShouldShowField(FieldDefinitionDto field, Dictionary<string, string> collectedData);
}

public class FieldCollectionService : IFieldCollectionService
{
    public ILogger Logger { get; set; } = NullLogger.Instance;

    public FieldDefinitionDto GetNextField(
        List<FieldDefinitionDto> fields,
        Dictionary<string, string> collectedData,
        Dictionary<string, string> allSessionData = null)
    {
        if (fields == null || fields.Count == 0)
            return null;

        // Find first uncollected field that should be shown
        var nextField = fields
            .OrderBy(f => f.Order)
            .FirstOrDefault(f =>
                !collectedData.ContainsKey(f.FieldName) &&
                ShouldShowField(f, collectedData));

        return nextField;
    }

    public string GetNextFieldPrompt(
        List<FieldDefinitionDto> fields,
        Dictionary<string, string> collectedData,
        Dictionary<string, string> allSessionData = null)
    {
        var nextField = GetNextField(fields, collectedData, allSessionData);
        
        if (nextField == null)
            return string.Empty;

        var prompt = new System.Text.StringBuilder();
        prompt.AppendLine($"**{nextField.DisplayName}**");
        prompt.AppendLine();
        prompt.AppendLine(nextField.Prompt);

        // Add allowed values for select fields
        if (nextField.DataType?.ToLower() == "select" && !string.IsNullOrEmpty(nextField.AllowedValues))
        {
            try
            {
                var options = JsonSerializer.Deserialize<List<string>>(nextField.AllowedValues);
                if (options?.Count > 0)
                {
                    prompt.AppendLine();
                    prompt.AppendLine("**Options:** " + string.Join(" / ", options));
                }
            }
            catch
            {
                // Ignore parsing errors
            }
        }

        // Add help text if provided
        if (!string.IsNullOrEmpty(nextField.HelpText))
        {
            prompt.AppendLine();
            prompt.AppendLine($"*{nextField.HelpText}*");
        }

        return prompt.ToString();
    }

    public (bool IsValid, string ErrorMessage) ValidateFieldInput(string userInput, FieldDefinitionDto field)
    {
        if (string.IsNullOrWhiteSpace(userInput))
        {
            if (field.Required)
            {
                return (false, field.ErrorMessage ?? $"{field.DisplayName} is required. Please provide a value.");
            }
            return (true, string.Empty);
        }

        var dataType = field.DataType?.ToLower() ?? "string";

        try
        {
            return dataType switch
            {
                "email" => ValidateEmail(userInput, field),
                "phone" => ValidatePhone(userInput, field),
                "date" => ValidateDate(userInput, field),
                "time" => ValidateTime(userInput, field),
                "select" => ValidateSelect(userInput, field),
                "number" => ValidateNumber(userInput, field),
                "boolean" => ValidateBoolean(userInput, field),
                "url" => ValidateUrl(userInput, field),
                "string" or "textarea" => ValidateString(userInput, field),
                _ => (true, string.Empty)
            };
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error validating field {field.FieldName}: {ex.Message}");
            return (false, "An error occurred during validation. Please try again.");
        }
    }

    public void StoreFieldValue(string fieldName, string value, Dictionary<string, string> collectedData)
    {
        if (collectedData == null)
            return;

        collectedData[fieldName] = value;
    }

    public bool AreAllFieldsCollected(List<FieldDefinitionDto> fields, Dictionary<string, string> collectedData)
    {
        if (fields == null || collectedData == null)
            return false;

        return fields
            .Where(f => f.Required)
            .All(f => collectedData.ContainsKey(f.FieldName));
    }

    public string GenerateCompletionMessage(
        Dictionary<string, string> collectedData,
        string templateMessage,
        List<FieldDefinitionDto> fields)
    {
        if (string.IsNullOrEmpty(templateMessage))
            return "Thank you! Your information has been received.";

        var message = templateMessage;

        // Replace field name placeholders with collected values
        foreach (var kvp in collectedData ?? new Dictionary<string, string>())
        {
            message = message.Replace($"{{{kvp.Key}}}", kvp.Value);
        }

        // Replace field display names with collected values
        if (fields != null)
        {
            foreach (var field in fields)
            {
                if (collectedData?.TryGetValue(field.FieldName, out var value) == true)
                {
                    message = message.Replace($"{{{field.DisplayName}}}", value);
                }
            }
        }

        return message;
    }

    public string GenerateSummary(Dictionary<string, string> collectedData, List<FieldDefinitionDto> fields)
    {
        if (collectedData == null || collectedData.Count == 0)
            return string.Empty;

        var summary = new System.Text.StringBuilder();
        summary.AppendLine("**Summary of Information Provided:**");
        summary.AppendLine();

        var fieldMap = fields?.ToDictionary(f => f.FieldName) ?? new Dictionary<string, FieldDefinitionDto>();

        foreach (var kvp in collectedData.OrderBy(x => fieldMap.TryGetValue(x.Key, out var f) ? f.Order : int.MaxValue))
        {
            var displayName = fieldMap.TryGetValue(kvp.Key, out var field) ? field.DisplayName : kvp.Key;
            summary.AppendLine($"• **{displayName}**: {kvp.Value}");
        }

        return summary.ToString();
    }

    public List<FieldDefinitionDto> DeserializeFields(string fieldsJson)
    {
        if (string.IsNullOrWhiteSpace(fieldsJson))
            return new List<FieldDefinitionDto>();

        try
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var fields = JsonSerializer.Deserialize<List<FieldDefinitionDto>>(fieldsJson, options);
            return fields?.OrderBy(f => f.Order).ToList() ?? new List<FieldDefinitionDto>();
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error deserializing fields: {ex.Message}");
            return new List<FieldDefinitionDto>();
        }
    }

    public bool ShouldShowField(FieldDefinitionDto field, Dictionary<string, string> collectedData)
    {
        // If no conditional visibility, always show
        if (string.IsNullOrEmpty(field.ShowIfFieldValue))
            return true;

        // Parse condition: "fieldName:value"
        var parts = field.ShowIfFieldValue.Split(':');
        if (parts.Length != 2)
            return true;

        var dependentFieldName = parts[0];
        var expectedValue = parts[1];

        if (collectedData?.TryGetValue(dependentFieldName, out var actualValue) == true)
        {
            return actualValue.Equals(expectedValue, StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    #region Validation Methods

    private (bool IsValid, string ErrorMessage) ValidateEmail(string input, FieldDefinitionDto field)
    {
        var emailPattern = @"^[^\s@]+@[^\s@]+\.[^\s@]+$";
        if (!System.Text.RegularExpressions.Regex.IsMatch(input, emailPattern))
        {
            return (false, field.ErrorMessage ?? "Please enter a valid email address (e.g., john@example.com).");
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

        return (false, field.ErrorMessage ?? "Please select from the available options.");
    }

    private (bool IsValid, string ErrorMessage) ValidateNumber(string input, FieldDefinitionDto field)
    {
        if (decimal.TryParse(input, out var number))
        {
            if (!string.IsNullOrEmpty(field.Validation))
            {
                try
                {
                    var validation = JsonSerializer.Deserialize<Dictionary<string, object>>(field.Validation);

                    if (validation?.TryGetValue("min", out var minObj) == true 
                        && decimal.TryParse(minObj?.ToString(), out var min) 
                        && number < min)
                    {
                        return (false, field.ErrorMessage ?? $"Please enter a number at least {min}.");
                    }

                    if (validation?.TryGetValue("max", out var maxObj) == true 
                        && decimal.TryParse(maxObj?.ToString(), out var max) 
                        && number > max)
                    {
                        return (false, field.ErrorMessage ?? $"Please enter a number no more than {max}.");
                    }
                }
                catch { }
            }
            return (true, string.Empty);
        }
        return (false, field.ErrorMessage ?? "Please enter a valid number.");
    }

    private (bool IsValid, string ErrorMessage) ValidateBoolean(string input, FieldDefinitionDto field)
    {
        var value = input.ToLower();
        if (value is "yes" or "no" or "true" or "false" or "y" or "n")
        {
            return (true, string.Empty);
        }
        return (false, field.ErrorMessage ?? "Please answer yes or no.");
    }

    private (bool IsValid, string ErrorMessage) ValidateUrl(string input, FieldDefinitionDto field)
    {
        if (Uri.TryCreate(input, UriKind.Absolute, out var uriResult))
        {
            if (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps)
            {
                return (true, string.Empty);
            }
        }
        return (false, field.ErrorMessage ?? "Please enter a valid URL (e.g., https://example.com).");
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

    #endregion
}
```

---

## Step 3: Create Generic Action Configuration DTOs

Update the `AppointmentActionConfigDto` to use generic field collection:

```csharp
/// <summary>
/// Appointment-specific action configuration
/// Now uses generic field collection engine
/// </summary>
public class AppointmentActionConfigDto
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
    /// Fields to collect using generic collection engine
    /// Stored as JSON array string
    /// </summary>
    [JsonPropertyName("fields")]
    public string Fields { get; set; }

    /// <summary>
    /// Storage location in ChatSession
    /// Default: "AppointmentAttributes"
    /// </summary>
    [JsonPropertyName("storageKey")]
    public string StorageKey { get; set; } = "AppointmentAttributes";

    /// <summary>
    /// Collection mode: "progressive", "batch", "optional"
    /// </summary>
    [JsonPropertyName("collectionMode")]
    public string CollectionMode { get; set; } = "progressive";

    /// <summary>
    /// Confirmation message template
    /// </summary>
    [JsonPropertyName("confirmationMessage")]
    public string ConfirmationMessage { get; set; }
}
```

---

## Step 4: Update WebChatAgentExecutorV2

Inject the generic service and update appointment handling:

```csharp
private readonly IFieldCollectionService _fieldCollectionService;

public WebChatAgentExecutorV2(
    IRepository<Dataset, Guid> datasetRepository,
    IKnowledgeChunksAppService knowledgeChunksAppService,
    IAppConfigurationAccessor appConfigurationAccessor,
    IAppointmentLocationService appointmentLocationService,
    IWebChatLogicEngine logicEngine,
    IFieldCollectionService fieldCollectionService)
{
    _datasetRepository = datasetRepository;
    _knowledgeChunksAppService = knowledgeChunksAppService;
    _appConfiguration = appConfigurationAccessor.Configuration;
    _appointmentLocationService = appointmentLocationService;
    _logicEngine = logicEngine;
    _fieldCollectionService = fieldCollectionService;
}

/// <summary>
/// Processes appointment action using generic field collection
/// </summary>
private async Task<string> ProcessAppointmentActionAsync(ActionExecutionResult actionResult)
{
    if (!actionResult.Success || actionResult.Result == null)
        return string.Empty;

    var config = actionResult.Result as AppointmentActionConfigDto ?? new AppointmentActionConfigDto();
    
    if (string.IsNullOrEmpty(config.Fields))
    {
        // Fallback if no fields defined
        var response = new System.Text.StringBuilder();
        response.AppendLine("?? **Let's Schedule Your Appointment!**");
        response.AppendLine();
        response.AppendLine(config.Message ?? "I'd be happy to help you schedule an appointment.");
        return response.ToString();
    }

    // Use generic field collection service
    var fields = _fieldCollectionService.DeserializeFields(config.Fields);
    
    if (fields.Count == 0)
        return config.Message ?? "Unable to process appointment request at this time.";

    // Get next field prompt
    var nextFieldPrompt = _fieldCollectionService.GetNextFieldPrompt(fields, new Dictionary<string, string>());
    
    if (string.IsNullOrEmpty(nextFieldPrompt))
        return config.ConfirmationMessage ?? "All required information has been collected.";

    var response = new System.Text.StringBuilder();
    if (string.IsNullOrEmpty(config.Message))
    {
        response.AppendLine("?? **Let's Collect Your Information**");
        response.AppendLine();
    }
    else
    {
        response.AppendLine(config.Message);
        response.AppendLine();
    }

    response.Append(nextFieldPrompt);

    return response.ToString();
}
```

---

## Step 5: Update ChatSession Entity

Add flexible storage for any agent's collected data:

```csharp
/// <summary>
/// Collected appointment data (JSON serialized)
/// Stores fields collected via field collection service
/// </summary>
public string AppointmentAttributes { get; set; }

/// <summary>
/// Collected survey data (JSON serialized)
/// Stores fields for survey agents
/// </summary>
public string SurveyAttributes { get; set; }

/// <summary>
/// Collected lead data (JSON serialized)
/// Stores fields for lead capture agents
/// </summary>
public string LeadAttributes { get; set; }

/// <summary>
/// Generic attributes for any custom agent
/// Format: {"agentType": {"fieldName": "value"}}
/// </summary>
public string CustomAttributes { get; set; }

/// <summary>
/// Get collected data for a specific agent/form type
/// </summary>
public Dictionary<string, string> GetCollectedData(string storageKey)
{
    var json = storageKey switch
    {
        "AppointmentAttributes" => AppointmentAttributes,
        "SurveyAttributes" => SurveyAttributes,
        "LeadAttributes" => LeadAttributes,
        _ => null
    };

    if (string.IsNullOrEmpty(json))
        return new Dictionary<string, string>();

    try
    {
        return System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json)
            ?? new Dictionary<string, string>();
    }
    catch
    {
        return new Dictionary<string, string>();
    }
}

/// <summary>
/// Store collected data for a specific agent/form type
/// </summary>
public void SetCollectedData(string storageKey, Dictionary<string, string> data)
{
    var json = System.Text.Json.JsonSerializer.Serialize(data);

    switch (storageKey)
    {
        case "AppointmentAttributes":
            AppointmentAttributes = json;
            break;
        case "SurveyAttributes":
            SurveyAttributes = json;
            break;
        case "LeadAttributes":
            LeadAttributes = json;
            break;
        default:
            // Store in custom attributes
            if (CustomAttributes == null)
                CustomAttributes = "{}";
            
            var customData = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(CustomAttributes)
                ?? new Dictionary<string, object>();
            customData[storageKey] = data;
            CustomAttributes = System.Text.Json.JsonSerializer.Serialize(customData);
            break;
    }
}
```

---

## Step 6: Example JSON Configurations

### Appointment Agent
```json
{
  "paths": {
    "appointmentScheduling": {
      "conditions": [{"type": "in", "target": "userInputLower", "value": "[\"schedule\", \"appointment\"]"}],
      "actions": [
        {
          "type": "appointment",
          "config": "{\"step\": \"start\", \"message\": \"I'd be happy to help!\", \"fields\": \"[{\\\"fieldName\\\": \\\"customerName\\\", \\\"displayName\\\": \\\"Full Name\\\", \\\"prompt\\\": \\\"What is your full name?\\\", \\\"dataType\\\": \\\"string\\\", \\\"required\\\": true, \\\"order\\\": 1}, {\\\"fieldName\\\": \\\"customerEmail\\\", \\\"displayName\\\": \\\"Email\\\", \\\"prompt\\\": \\\"What is your email?\\\", \\\"dataType\\\": \\\"email\\\", \\\"required\\\": true, \\\"order\\\": 2}]\", \"storageKey\": \"AppointmentAttributes\", \"confirmationMessage\": \"Thank you! Your appointment details have been saved.\"}"
        }
      ]
    }
  }
}
```

### Survey Agent (Hypothetical)
```json
{
  "paths": {
    "survey": {
      "conditions": [{"type": "contains", "target": "userInputLower", "value": "feedback"}],
      "actions": [
        {
          "type": "fieldCollection",
          "config": "{\"collectionMode\": \"progressive\", \"initialMessage\": \"We'd love your feedback!\", \"fields\": \"[{\\\"fieldName\\\": \\\"satisfaction\\\", \\\"displayName\\\": \\\"Satisfaction Rating\\\", \\\"prompt\\\": \\\"On a scale of 1-5, how satisfied are you?\\\", \\\"dataType\\\": \\\"number\\\", \\\"required\\\": true, \\\"order\\\": 1}]\", \"storageKey\": \"SurveyAttributes\"}"
        }
      ]
    }
  }
}
```

### Lead Capture Agent (Hypothetical)
```json
{
  "paths": {
    "leadCapture": {
      "conditions": [{"type": "contains", "target": "userInputLower", "value": "interested"}],
      "actions": [
        {
          "type": "fieldCollection",
          "config": "{\"collectionMode\": \"progressive\", \"fields\": \"[{\\\"fieldName\\\": \\\"companyName\\\", \\\"displayName\\\": \\\"Company Name\\\", \\\"prompt\\\": \\\"What is your company name?\\\", \\\"dataType\\\": \\\"string\\\", \\\"required\\\": true}, {\\\"fieldName\\\": \\\"industry\\\", \\\"displayName\\\": \\\"Industry\\\", \\\"prompt\\\": \\\"What industry are you in?\\\", \\\"dataType\\\": \\\"select\\\", \\\"allowedValues\\\": \\\"[\\\\\\\"Technology\\\\\\\", \\\\\\\"Finance\\\\\\\", \\\\\\\"Healthcare\\\\\\\"]\\\", \\\"required\\\": true}]\", \"storageKey\": \"LeadAttributes\"}"
        }
      ]
    }
  }
}
```

---

## Benefits of This Approach

? **Metadata-driven** - All field definitions in JSON config
? **Agent-agnostic** - Works with any agent type
? **Extensible** - Easy to add new field types
? **Reusable** - One service for all field collection
? **Type-safe** - Strong validation for each data type
? **Flexible storage** - ChatSession supports multiple collection contexts
? **Conditional fields** - Show/hide based on previous answers
? **No hard-coded logic** - Pure configuration-driven
? **Easy to test** - Service is completely testable

---

## Next Steps

1. **Add DTOs** to `WebChatAgentLogicDto.cs`
2. **Create service** `FieldCollectionService.cs`
3. **Update executor** to use `IFieldCollectionService`
4. **Update ChatSession** with flexible storage methods
5. **Test with JSON** configurations
6. **Build other agents** using same pattern

This approach makes it trivial to add a new agent - just define the fields in JSON and you're done!
