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
/// Generic service for collecting and validating user input fields.
/// Used by any agent that needs to gather structured data from users in a progressive manner.
/// </summary>
public interface IFieldCollectionService : ITransientDependency
{
    /// <summary>
    /// Gets the next uncollected field that should be prompted for
    /// </summary>
    FieldDefinitionDto GetNextField(List<FieldDefinitionDto> fields, Dictionary<string, string> collectedData);

    /// <summary>
    /// Generates a prompt message for the next uncollected field
    /// </summary>
    string GetNextFieldPrompt(List<FieldDefinitionDto> fields, Dictionary<string, string> collectedData);

    /// <summary>
    /// Validates user input against a field's definition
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
    /// Deserializes field definitions from JSON string
    /// </summary>
    List<FieldDefinitionDto> DeserializeFields(string fieldsJson);
}

public class FieldCollectionService : IFieldCollectionService
{
    public ILogger Logger { get; set; } = NullLogger.Instance;

    public FieldDefinitionDto GetNextField(List<FieldDefinitionDto> fields, Dictionary<string, string> collectedData)
    {
        if (fields == null || fields.Count == 0)
            return null;

        // Find the first uncollected field
        var nextField = fields
            .OrderBy(f => f.Order)
            .FirstOrDefault(f => !collectedData.ContainsKey(f.FieldName));

        return nextField;
    }

    public string GetNextFieldPrompt(List<FieldDefinitionDto> fields, Dictionary<string, string> collectedData)
    {
        var nextField = GetNextField(fields, collectedData);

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
                "select" => ValidateSelect(userInput, field),
                "number" => ValidateNumber(userInput, field),
                "string" => ValidateString(userInput, field),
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
            return (true, string.Empty);
        }
        return (false, field.ErrorMessage ?? "Please enter a valid number.");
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
