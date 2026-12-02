using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Declarative logic configuration for WebChat agents.
/// Defines how the agent should process user input and route to different handlers.
/// This replaces hard-coded C# logic with configuration-driven decision trees.
/// </summary>
public class WebChatAgentLogicDto
{
    /// <summary>
    /// Version of the logic schema (for backward compatibility)
    /// </summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    /// <summary>
    /// Human-readable name for this logic configuration
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; }

    /// <summary>
    /// Description of what this agent does
    /// </summary>
    [JsonPropertyName("description")]
    public string Description { get; set; }

    /// <summary>
    /// Global settings for this agent
    /// </summary>
    [JsonPropertyName("settings")]
    public AgentSettingsDto Settings { get; set; } = new();

    /// <summary>
    /// List of decision trees/paths the agent can follow
    /// Each path is evaluated in order until one matches.
    /// Supports both array format and object format (with named paths).
    /// </summary>
    [JsonPropertyName("paths")]
    [JsonConverter(typeof(DecisionPathListConverter))]
    public List<DecisionPathDto> Paths { get; set; } = new();

    /// <summary>
    /// Fallback path if no other paths match
    /// </summary>
    [JsonPropertyName("fallback")]
    public DecisionPathDto Fallback { get; set; }

    /// <summary>
    /// Constructor that handles both array and object JSON formats for paths
    /// </summary>
    public WebChatAgentLogicDto() { }
}

/// <summary>
/// Global agent settings
/// </summary>
public class AgentSettingsDto
{
    /// <summary>
    /// Maximum number of context chunks to include in RAG
    /// </summary>
    [JsonPropertyName("maxContextChunks")]
    public int MaxContextChunks { get; set; } = 5;

    /// <summary>
    /// Minimum similarity threshold for vector search (0.0 - 1.0)
    /// </summary>
    [JsonPropertyName("similarityThreshold")]
    public float SimilarityThreshold { get; set; } = 0.5f;

    /// <summary>
    /// Temperature for AI model (0.0 - 1.0, affects randomness)
    /// </summary>
    [JsonPropertyName("temperature")]
    public float Temperature { get; set; } = 0.7f;

    /// <summary>
    /// Max tokens for AI response
    /// </summary>
    [JsonPropertyName("maxTokens")]
    public int MaxTokens { get; set; } = 2048;

    /// <summary>
    /// Whether to expand vague queries
    /// </summary>
    [JsonPropertyName("expandQueries")]
    public bool ExpandQueries { get; set; } = true;

    /// <summary>
    /// Whether to include source references in response
    /// </summary>
    [JsonPropertyName("includeSourceReferences")]
    public bool IncludeSourceReferences { get; set; } = true;
}

/// <summary>
/// A decision path represents one possible flow through the agent logic.
/// Each path has conditions that must be met and actions to take.
/// </summary>
public class DecisionPathDto
{
    /// <summary>
    /// Unique identifier for this path
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; set; }

    /// <summary>
    /// Human-readable name
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; }

    /// <summary>
    /// Conditions that must all be true for this path to execute
    /// If empty, path always executes
    /// </summary>
    [JsonPropertyName("conditions")]
    public List<ConditionDto> Conditions { get; set; } = new();

    /// <summary>
    /// Actions to take if conditions are met
    /// </summary>
    [JsonPropertyName("actions")]
    public List<ActionDto> Actions { get; set; } = new();

    /// <summary>
    /// Nested paths for if/else logic
    /// Evaluated only if parent conditions are met
    /// </summary>
    [JsonPropertyName("nestedPaths")]
    public List<DecisionPathDto> NestedPaths { get; set; } = new();
}

/// <summary>
/// A condition that evaluates the user input to determine if a path should execute
/// </summary>
public class ConditionDto
{
    /// <summary>
    /// Type of condition: "contains", "matches", "equals", "greaterThan", "lessThan", "hasProperty", "custom"
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; }

    /// <summary>
    /// What to check: "userInput", "userInputLower", "context", "time", "userData", "sessionStartTime", "sessionDuration", "custom"
    /// </summary>
    [JsonPropertyName("target")]
    public string Target { get; set; }

    /// <summary>
    /// The value to compare against (stored as JSON string for Swagger compatibility)
    /// Can be a string, number, array, or object depending on the condition type
    /// </summary>
    [JsonPropertyName("value")]
    public string Value { get; set; }

    /// <summary>
    /// For custom conditions: JavaScript or C# expression
    /// </summary>
    [JsonPropertyName("expression")]
    public string Expression { get; set; }

    /// <summary>
    /// Logical operator for combining with next condition: "and", "or"
    /// </summary>
    [JsonPropertyName("operator")]
    public string Operator { get; set; } = "and";

    /// <summary>
    /// Whether to negate this condition (NOT)
    /// </summary>
    [JsonPropertyName("negate")]
    public bool Negate { get; set; }
}

/// <summary>
/// An action to take when conditions are met
/// </summary>
public class ActionDto
{
    /// <summary>
    /// Type of action: "rag", "appointment", "redirect", "transform", "aggregate", "custom"
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; }

    /// <summary>
    /// Action-specific configuration (stored as JSON string for Swagger compatibility)
    /// </summary>
    [JsonPropertyName("config")]
    public string Config { get; set; }

    /// <summary>
    /// Output variable name to store result
    /// </summary>
    [JsonPropertyName("outputVar")]
    public string OutputVar { get; set; }

    /// <summary>
    /// Whether to stop processing if this action fails
    /// </summary>
    [JsonPropertyName("stopOnError")]
    public bool StopOnError { get; set; } = false;
}

/// <summary>
/// Configuration for RAG (Retrieval-Augmented Generation) action
/// </summary>
public class RagActionConfigDto
{
    /// <summary>
    /// Search query (can use variables like {userInput})
    /// </summary>
    [JsonPropertyName("query")]
    public string Query { get; set; }

    /// <summary>
    /// Number of chunks to retrieve
    /// </summary>
    [JsonPropertyName("topK")]
    public int TopK { get; set; } = 5;

    /// <summary>
    /// Minimum similarity threshold for this RAG call
    /// </summary>
    [JsonPropertyName("similarityThreshold")]
    public float? SimilarityThreshold { get; set; }

    /// <summary>
    /// Transform/process the RAG results
    /// </summary>
    [JsonPropertyName("resultTransform")]
    public string ResultTransform { get; set; }

    /// <summary>
    /// Custom prompt template for this RAG
    /// </summary>
    [JsonPropertyName("promptTemplate")]
    public string PromptTemplate { get; set; }
}

/// <summary>
/// Configuration for appointment scheduling action
/// </summary>
public class AppointmentActionConfigDto
{
    /// <summary>
    /// Step in appointment flow: "start", "selectPostalCode", "selectCounty", "selectStore", "confirmBooking"
    /// </summary>
    [JsonPropertyName("step")]
    public string Step { get; set; }

    /// <summary>
    /// Override message for this step
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; set; }

    /// <summary>
    /// Custom styling or formatting (stored as JSON string for Swagger compatibility)
    /// </summary>
    [JsonPropertyName("formatting")]
    public string Formatting { get; set; }
}

/// <summary>
/// Configuration for redirect action (route to different handler)
/// </summary>
public class RedirectActionConfigDto
{
    /// <summary>
    /// Target handler: "appointment", "dashboard", "api", "custom"
    /// </summary>
    [JsonPropertyName("target")]
    public string Target { get; set; }

    /// <summary>
    /// Parameters to pass to the handler (stored as JSON string for Swagger compatibility)
    /// </summary>
    [JsonPropertyName("parameters")]
    public string Parameters { get; set; }
}

/// <summary>
/// Configuration for transform action (modify/process data)
/// </summary>
public class TransformActionConfigDto
{
    /// <summary>
    /// Type of transformation: "filter", "map", "aggregate", "format", "custom"
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; }

    /// <summary>
    /// Transform expression or configuration
    /// </summary>
    [JsonPropertyName("expression")]
    public string Expression { get; set; }

    /// <summary>
    /// Input variable to transform
    /// </summary>
    [JsonPropertyName("input")]
    public string Input { get; set; }
}

/// <summary>
/// Configuration for aggregate action (combine multiple data sources)
/// </summary>
public class AggregateActionConfigDto
{
    /// <summary>
    /// List of variables to aggregate
    /// </summary>
    [JsonPropertyName("sources")]
    public List<string> Sources { get; set; } = new();

    /// <summary>
    /// Aggregation method: "combine", "merge", "concat", "priority"
    /// </summary>
    [JsonPropertyName("method")]
    public string Method { get; set; }

    /// <summary>
    /// Priority order if using priority method
    /// </summary>
    [JsonPropertyName("priority")]
    public List<string> Priority { get; set; } = new();
}

/// <summary>
/// ChatSession context passed to the logic engine
/// Contains session metadata for conditional routing
/// </summary>
public class ChatSessionContextDto
{
    /// <summary>
    /// Session ID
    /// </summary>
    [JsonPropertyName("sessionId")]
    public Guid? SessionId { get; set; }

    /// <summary>
    /// Session start time (UTC)
    /// </summary>
    [JsonPropertyName("sessionStartTime")]
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// Session end time (UTC)
    /// </summary>
    [JsonPropertyName("sessionEndTime")]
    public DateTime? EndTime { get; set; }

    /// <summary>
    /// Duration in minutes
    /// </summary>
    [JsonPropertyName("sessionDurationMinutes")]
    public int? DurationMinutes { get; set; }

    /// <summary>
    /// Customer name
    /// </summary>
    [JsonPropertyName("customerName")]
    public string CustomerName { get; set; }

    /// <summary>
    /// Customer email
    /// </summary>
    [JsonPropertyName("customerEmail")]
    public string CustomerEmail { get; set; }

    /// <summary>
    /// Customer phone
    /// </summary>
    [JsonPropertyName("customerPhone")]
    public string CustomerPhone { get; set; }

    /// <summary>
    /// Postal code (for appointment context)
    /// </summary>
    [JsonPropertyName("postalCode")]
    public string PostalCode { get; set; }

    /// <summary>
    /// County (for appointment context)
    /// </summary>
    [JsonPropertyName("county")]
    public string County { get; set; }

    /// <summary>
    /// Appointment status if applicable
    /// </summary>
    [JsonPropertyName("appointmentStatus")]
    public string AppointmentStatus { get; set; }

    /// <summary>
    /// Whether this is a returning customer (session has ended before)
    /// </summary>
    [JsonPropertyName("isReturningCustomer")]
    public bool IsReturningCustomer { get; set; }

    /// <summary>
    /// Last activity time (UTC)
    /// </summary>
    [JsonPropertyName("lastActivityTime")]
    public DateTime? LastActivityTime { get; set; }
}

/// <summary>
/// Represents a field to collect from the user during field collection actions.
/// Used for progressive data collection in appointment scheduling, surveys, leads, etc.
/// </summary>
public class FieldDefinitionDto
{
    /// <summary>
    /// Unique field identifier (e.g., "customerName", "customerEmail", "issueDescription")
    /// Used as key when storing in ChatSession attributes
    /// </summary>
    [JsonPropertyName("fieldName")]
    public string FieldName { get; set; }

    /// <summary>
    /// Display name for UI (e.g., "Full Name", "Email Address")
    /// </summary>
    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; }

    /// <summary>
    /// Prompt to show user (e.g., "What is your full name?")
    /// </summary>
    [JsonPropertyName("prompt")]
    public string Prompt { get; set; }

    /// <summary>
    /// Data type for validation:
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
}

/// <summary>
/// Configuration for field collection action
/// Used to progressively collect user input (name, email, phone, etc.)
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
    /// Example: "Thank you! You selected {windowStyle}. We'll help you find the perfect product."
    /// If not provided, uses default: "Thanks — I've finished collecting details for {topicName}"
    /// </summary>
    [JsonPropertyName("completionMessage")]
    public string CompletionMessage { get; set; }

    /// <summary>
    /// Whether to show raw collected field data in the completion message
    /// Default: false (only shows custom completionMessage)
    /// Set to true to show: fieldName: fieldValue for each collected field
    /// </summary>
    [JsonPropertyName("showCollectedDataInMessage")]
    public bool ShowCollectedDataInMessage { get; set; } = false;

    /// <summary>
    /// Message shown when collection is complete but before showing collected data
    /// Use for transitions: "Here's what I collected:"
    /// </summary>
    [JsonPropertyName("dataHeaderMessage")]
    public string DataHeaderMessage { get; set; }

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
    /// Whether to allow completion when a required field is marked as "completionField"
    /// If true, collection ends immediately when this field is answered
    /// Example: User selects "Consultation" in appointmentType and collection ends
    /// Default: false (requires all required fields)
    /// </summary>
    [JsonPropertyName("allowEarlyCompletion")]
    public bool AllowEarlyCompletion { get; set; } = false;

    /// <summary>
    /// Single trigger field (legacy support)
    /// Deprecated: Use completionTriggerFields array instead
    /// Only used if allowEarlyCompletion is true and completionTriggerFields is empty
    /// Example: "appointmentType" - when user selects this, collection ends
    /// </summary>
    [JsonPropertyName("completionTriggerField")]
    public string CompletionTriggerField { get; set; }

    /// <summary>
    /// Multiple trigger fields that can end collection early
    /// Each entry defines a field and the values that trigger completion
    /// Allows different completion messages based on which field triggered it
    /// Example: [
    ///   { "fieldName": "appointmentType", "triggerValues": ["Custom", "Emergency"], "message": "Got it! We'll connect you with a specialist." },
    ///   { "fieldName": "serviceType", "triggerValues": ["Emergency"], "message": "Your emergency request is being prioritized." }
    /// ]
    /// </summary>
    [JsonPropertyName("completionTriggerFields")]
    public List<CompletionTriggerFieldDto> CompletionTriggerFields { get; set; } = new();

    /// <summary>
    /// Message to show if early completion is triggered (legacy single field support)
    /// Deprecated: Use completionTriggerFields[].message instead
    /// Use to guide user on what happens next
    /// Example: "Got it! We'll process your {fieldName} request right away."
    /// </summary>
    [JsonPropertyName("earlyCompletionMessage")]
    public string EarlyCompletionMessage { get; set; }
}

/// <summary>
/// Defines when and how early completion is triggered for a specific field
/// Used in FieldCollectionActionConfigDto.completionTriggerFields array
/// Allows multiple fields and values to trigger completion with different messages
/// </summary>
public class CompletionTriggerFieldDto
{
    /// <summary>
    /// Field name that can trigger early completion
    /// Must match a fieldName in the fields array
    /// Example: "appointmentType", "serviceLevel", "urgency"
    /// </summary>
    [JsonPropertyName("fieldName")]
    public string FieldName { get; set; }

    /// <summary>
    /// Specific values that trigger completion when selected
    /// If user selects any of these values, collection ends
    /// Can be a single value or array of values
    /// Example for appointmentType: ["Custom", "Emergency"]
    /// Example for serviceLevel: ["Enterprise"]
    /// </summary>
    [JsonPropertyName("triggerValues")]
    public List<string> TriggerValues { get; set; } = new();

    /// <summary>
    /// Custom message to show when this trigger is activated
    /// Can use {fieldName} placeholder to reference the field value
    /// If empty, falls back to earlyCompletionMessage or default message
    /// Example: "Got it! We'll connect you with a specialist for {appointmentType}."
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; set; }

    /// <summary>
    /// Optional next path or action to route to
    /// If specified, completion can trigger a different path
    /// Example: "specialistPath", "emergencyHandling"
    /// </summary>
    [JsonPropertyName("routeTo")]
    public string RouteTo { get; set; }

    /// <summary>
    /// Priority/order for evaluation if multiple triggers match
    /// Lower number = higher priority
    /// Default: 100
    /// </summary>
    [JsonPropertyName("priority")]
    public int Priority { get; set; } = 100;

    /// <summary>
    /// Whether this trigger should also require confirmation before completing
    /// Useful for destructive or important selections
    /// Example: true for "Cancel Appointment"
    /// </summary>
    [JsonPropertyName("requireConfirmation")]
    public bool RequireConfirmation { get; set; } = false;

    /// <summary>
    /// Confirmation prompt if requireConfirmation is true
    /// Example: "Are you sure you want to cancel your appointment?"
    /// </summary>
    [JsonPropertyName("confirmationPrompt")]
    public string ConfirmationPrompt { get; set; }
}

/// <summary>
/// Custom JSON converter to handle both array and object formats for decision paths
/// </summary>
public class DecisionPathListConverter : JsonConverter<List<DecisionPathDto>>
{
    public override List<DecisionPathDto> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var paths = new List<DecisionPathDto>();

        if (reader.TokenType == JsonTokenType.StartArray)
        {
            // Handle array format: [ { id: "path1", ... }, { id: "path2", ... } ]
            var arrayList = JsonSerializer.Deserialize<List<DecisionPathDto>>(ref reader, options);
            if (arrayList != null)
            {
                paths.AddRange(arrayList);
            }
        }
        else if (reader.TokenType == JsonTokenType.StartObject)
        {
            // Handle object format: { pathName1: { ... }, pathName2: { ... } }
            using (JsonDocument doc = JsonDocument.ParseValue(ref reader))
            {
                foreach (var property in doc.RootElement.EnumerateObject())
                {
                    var pathJson = property.Value.GetRawText();
                    var path = JsonSerializer.Deserialize<DecisionPathDto>(pathJson, options);
                    if (path != null)
                    {
                        // Set id from property name if not already set
                        if (string.IsNullOrEmpty(path.Id))
                        {
                            path.Id = property.Name;
                        }
                        paths.Add(path);
                    }
                }
            }
        }

        return paths;
    }

    public override void Write(Utf8JsonWriter writer, List<DecisionPathDto> value, JsonSerializerOptions options)
    {
        // Write as array format
        JsonSerializer.Serialize(writer, value, options);
    }
}

