using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Represents a complete guided flow definition.
/// A flow is a directed graph of nodes that guide users through a conversation.
/// This replaces the complex nested "field collection with triggers" model with a cleaner node-based architecture.
/// </summary>
public class GuidedFlowDefinitionDto
{
    /// <summary>
    /// Unique identifier for this flow
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; set; }

    /// <summary>
    /// Human-readable name for the flow
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; }

    /// <summary>
    /// Description of what this flow does
    /// </summary>
    [JsonPropertyName("description")]
    public string Description { get; set; }

    /// <summary>
    /// Schema version for backward compatibility
    /// </summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    /// <summary>
    /// ID of the entry node where flow starts
    /// </summary>
    [JsonPropertyName("entryNodeId")]
    public string EntryNodeId { get; set; }

    /// <summary>
    /// All nodes in the flow (keyed by node ID for quick lookup)
    /// </summary>
    [JsonPropertyName("nodes")]
    public Dictionary<string, GuidedFlowNodeDto> Nodes { get; set; } = new();

    /// <summary>
    /// Global flow settings
    /// </summary>
    [JsonPropertyName("settings")]
    public GuidedFlowSettingsDto Settings { get; set; } = new();
}

/// <summary>
/// Global settings for a guided flow
/// </summary>
public class GuidedFlowSettingsDto
{
    /// <summary>
    /// Maximum retries for input validation
    /// </summary>
    [JsonPropertyName("maxValidationRetries")]
    public int MaxValidationRetries { get; set; } = 3;

    /// <summary>
    /// Maximum flow execution time in seconds
    /// </summary>
    [JsonPropertyName("timeoutSeconds")]
    public int TimeoutSeconds { get; set; } = 300;

    /// <summary>
    /// Whether to allow users to go back to previous nodes
    /// </summary>
    [JsonPropertyName("allowBacktrack")]
    public bool AllowBacktrack { get; set; } = false;

    /// <summary>
    /// Default message when no matching branch found
    /// </summary>
    [JsonPropertyName("defaultErrorMessage")]
    public string DefaultErrorMessage { get; set; } = "Sorry, I didn't understand that. Please try again.";
}

/// <summary>
/// Base class for all node types in a guided flow.
/// A node is a single step in the conversation flow.
/// </summary>
[JsonDerivedType(typeof(MessageNodeDto), typeDiscriminator: "message")]
[JsonDerivedType(typeof(InputNodeDto), typeDiscriminator: "input")]
[JsonDerivedType(typeof(ValidatorNodeDto), typeDiscriminator: "validator")]
[JsonDerivedType(typeof(SwitchNodeDto), typeDiscriminator: "switch")]
[JsonDerivedType(typeof(ConfirmationNodeDto), typeDiscriminator: "confirmation")]
[JsonDerivedType(typeof(ActionNodeDto), typeDiscriminator: "action")]
[JsonDerivedType(typeof(EndNodeDto), typeDiscriminator: "end")]
public abstract class GuidedFlowNodeDto
{
    /// <summary>
    /// Unique identifier for this node within the flow
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; set; }

    /// <summary>
    /// Node type: message, input, switch, confirmation, action, end
    /// </summary>
    [JsonPropertyName("type")]
    public abstract string NodeType { get; }

    /// <summary>
    /// Human-readable name for this node
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; }

    /// <summary>
    /// Description of what this node does
    /// </summary>
    [JsonPropertyName("description")]
    public string Description { get; set; }
}

/// <summary>
/// A message node simply displays information to the user.
/// Used for: greetings, explanations, confirmations shown to user.
/// Example: "Welcome to Windows Support" or "Your appointment has been scheduled"
/// </summary>
public class MessageNodeDto : GuidedFlowNodeDto
{
    public override string NodeType => "message";

    /// <summary>
    /// The message text to display to the user
    /// Can include {variable} placeholders that get replaced with values
    /// Example: "Hello {customerName}, your appointment is on {appointmentDate}"
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; set; }

    /// <summary>
    /// ID of the next node to navigate to
    /// If not specified, flow ends after displaying message
    /// </summary>
    [JsonPropertyName("nextNodeId")]
    public string NextNodeId { get; set; }

    /// <summary>
    /// Optional formatting for the message (markdown, html, etc)
    /// </summary>
    [JsonPropertyName("format")]
    public string Format { get; set; } = "plain";

    /// <summary>
    /// Whether this message should be shown only once per session
    /// </summary>
    [JsonPropertyName("showOnce")]
    public bool ShowOnce { get; set; } = false;
}

/// <summary>
/// An input node collects a single value from the user.
/// This is simpler than the field collection - one field, one question.
/// For multiple fields, chain multiple input nodes.
/// </summary>
public class InputNodeDto : GuidedFlowNodeDto
{
    public override string NodeType => "input";

    /// <summary>
    /// The question/prompt to ask the user
    /// </summary>
    [JsonPropertyName("prompt")]
    public string Prompt { get; set; }

    /// <summary>
    /// Field type: text, email, phone, date, number, select, textarea
    /// Determines validation rules and UI rendering
    /// </summary>
    [JsonPropertyName("fieldType")]
    public string FieldType { get; set; } = "text";

    /// <summary>
    /// Variable name to store the collected value
    /// Example: "customerName" ? stored as {customerName} for later use
    /// </summary>
    [JsonPropertyName("variableName")]
    public string VariableName { get; set; }

    /// <summary>
    /// Whether this field is required
    /// </summary>
    [JsonPropertyName("required")]
    public bool Required { get; set; } = true;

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
    /// For select/radio fields: list of allowed options
    /// JSON array string or key-value pairs
    /// Example: "[\"Windows\", \"Doors\", \"Skylights\"]"
    /// </summary>
    [JsonPropertyName("options")]
    public List<string> Options { get; set; } = new();

    /// <summary>
    /// Validation rules (JSON object as string)
    /// Example: {"pattern": "^\\d{10}$", "minLength": 2}
    /// </summary>
    [JsonPropertyName("validation")]
    public string Validation { get; set; }

    /// <summary>
    /// Error message shown if validation fails
    /// </summary>
    [JsonPropertyName("errorMessage")]
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Always routes to this next node regardless of input
    /// Used for simple sequential flows
    /// If switchNodeId is set, use that instead for branching logic
    /// </summary>
    [JsonPropertyName("nextNodeId")]
    public string NextNodeId { get; set; }

    /// <summary>
    /// If set, input value is compared against this switch node's routes
    /// Allows branching based on the input value
    /// </summary>
    [JsonPropertyName("switchNodeId")]
    public string SwitchNodeId { get; set; }
}

/// <summary>
/// A validator node validates a variable (typically from a previous input) using multiple strategies.
/// 
/// Validation strategies (in priority order):
/// 1. **allowedValues**: Check if value is in a predefined list (best for postal codes, counties, fixed options)
/// 2. **regex**: Pattern matching using regular expressions (flexible format validation)
/// 3. **function**: Call a backend function for complex validation (e.g., database lookup, API call)
/// 4. **rag**: Use RAG/LLM to interpret and validate the input intelligently (e.g., "is this a valid postal code?")
/// 5. **custom**: Custom validation logic (stored as JSON expression or JavaScript)
/// 
/// Example: For postal code validation:
/// - Use allowedValues if you have a small list of valid codes
/// - Use regex for format validation (e.g., "^\d{5}(-\d{4})?$")
/// - Use function to look up postal codes in a database
/// - Use rag for natural language understanding (user says "twelve three four five" ? validate as postal code)
/// 
/// The validator sits between an input node and a switch/next node to ensure data quality before routing.
/// If validation fails, user is routed to errorNodeId or asked to retry (up to maxRetries).
/// </summary>
public class ValidatorNodeDto : GuidedFlowNodeDto
{
    public override string NodeType => "validator";

    /// <summary>
    /// Name of the variable to validate (e.g., "postalCode" from previous InputNode)
    /// </summary>
    [JsonPropertyName("variableName")]
    public string VariableName { get; set; }

    /// <summary>
    /// Primary validation strategy: "allowedValues", "regex", "function", "rag", "custom"
    /// </summary>
    [JsonPropertyName("validationStrategy")]
    public string ValidationStrategy { get; set; } = "allowedValues";

    /// <summary>
    /// Configuration for the chosen validation strategy (stored as JSON string)
    /// 
    /// For allowedValues: 
    ///   {"values": ["12345", "23456", "34567"], "caseSensitive": false}
    /// 
    /// For regex:
    ///   {"pattern": "^\\d{5}(-\\d{4})?$", "caseSensitive": false}
    /// 
    /// For function:
    ///   {"endpoint": "https://api.example.com/validate-postal-code", "method": "POST", "timeout": 5000}
    /// 
    /// For rag:
    ///   {"prompt": "Is '{value}' a valid {fieldType}? Answer with yes/no.", "confidence": 0.8}
    /// 
    /// For custom:
    ///   {"expression": "value.length >= 5 && value.length <= 10"}
    /// </summary>
    [JsonPropertyName("strategyConfig")]
    public string StrategyConfig { get; set; }

    /// <summary>
    /// Maximum number of retries if validation fails
    /// </summary>
    [JsonPropertyName("maxRetries")]
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// Message to show when validation fails
    /// Can use {value} placeholder to include user's input
    /// Example: "'{value}' is not a valid postal code. Please try again."
    /// </summary>
    [JsonPropertyName("errorMessage")]
    public string ErrorMessage { get; set; } = "That doesn't appear to be valid. Please try again.";

    /// <summary>
    /// Message to show when max retries exceeded
    /// Can use {variable} placeholders
    /// </summary>
    [JsonPropertyName("maxRetriesExceededMessage")]
    public string MaxRetriesExceededMessage { get; set; } = "We've reached the retry limit. Let's move on.";

    /// <summary>
    /// Node ID to navigate to on successful validation
    /// </summary>
    [JsonPropertyName("successNodeId")]
    public string SuccessNodeId { get; set; }

    /// <summary>
    /// Node ID to navigate to if validation fails after max retries
    /// </summary>
    [JsonPropertyName("errorNodeId")]
    public string ErrorNodeId { get; set; }

    /// <summary>
    /// Optional variable to store the validation result (true/false)
    /// </summary>
    [JsonPropertyName("resultVariableName")]
    public string ResultVariableName { get; set; }

    /// <summary>
    /// Optional variable to store validation error details
    /// Useful for logging or passing error info to next nodes
    /// </summary>
    [JsonPropertyName("errorDetailVariableName")]
    public string ErrorDetailVariableName { get; set; }

    /// <summary>
    /// Whether to normalize/transform the input if validation succeeds
    /// Example: uppercase postal codes, format phone numbers, trim whitespace
    /// Config format: {"transform": "uppercase|lowercase|trim|format", "formatPattern": "(###) ###-####"}
    /// </summary>
    [JsonPropertyName("normalizeOnSuccess")]
    public string NormalizeOnSuccess { get; set; }

    /// <summary>
    /// Whether to allow partial matches for allowedValues strategy
    /// Example: "12345" matches if "12345-6789" is in allowed values
    /// </summary>
    [JsonPropertyName("allowPartialMatch")]
    public bool AllowPartialMatch { get; set; } = false;

    /// <summary>
    /// Whether to perform case-insensitive matching (applies to most strategies)
    /// </summary>
    [JsonPropertyName("caseSensitive")]
    public bool CaseSensitive { get; set; } = false;

    /// <summary>
    /// Hint or help message to show user if they're struggling with validation
    /// Shown after first validation failure
    /// </summary>
    [JsonPropertyName("helpMessage")]
    public string HelpMessage { get; set; }
}

/// <summary>
/// A SWITCH node is where the magic happens!
/// It's a decision/router node that evaluates the user's answer and routes to different next nodes.
/// This is what you asked about: "if user selects Windows, go to path A; if Doors, go to path B"
/// 
/// Think of it like a case/switch statement:
/// 
/// switch (userAnswer) {
///   case "Windows": goto windowsPath;
///   case "Doors": goto doorsPath;
///   case "Skylights": goto skylightsPath;
///   default: goto defaultPath;
/// }
/// </summary>
public class SwitchNodeDto : GuidedFlowNodeDto
{
    public override string NodeType => "switch";

    /// <summary>
    /// Name of the variable to evaluate (e.g., "productType" from a previous InputNode)
    /// The value of this variable determines which branch to take
    /// </summary>
    [JsonPropertyName("variableName")]
    public string VariableName { get; set; }

    /// <summary>
    /// The routes/branches for this switch
    /// Key = user answer value (e.g., "Windows", "Doors", "Skylights")
    /// Value = node ID to navigate to for that answer
    /// </summary>
    [JsonPropertyName("routes")]
    public Dictionary<string, string> Routes { get; set; } = new();

    /// <summary>
    /// Node ID to navigate to if value doesn't match any route
    /// </summary>
    [JsonPropertyName("defaultNodeId")]
    public string DefaultNodeId { get; set; }

    /// <summary>
    /// Whether the matching is case-sensitive
    /// </summary>
    [JsonPropertyName("caseSensitive")]
    public bool CaseSensitive { get; set; } = false;

    /// <summary>
    /// Match type: exact, contains, startswith, regex
    /// 'exact' = user input must exactly match a route key
    /// 'contains' = route key appears anywhere in user input
    /// 'startswith' = user input starts with route key
    /// 'regex' = route keys are treated as regex patterns
    /// </summary>
    [JsonPropertyName("matchType")]
    public string MatchType { get; set; } = "exact";
}

/// <summary>
/// A confirmation node asks the user to confirm something important.
/// Used before destructive actions (cancel, delete) or major decisions (upgrade, purchase).
/// Routes to different nodes based on user confirming (yes) or canceling (no).
/// </summary>
public class ConfirmationNodeDto : GuidedFlowNodeDto
{
    public override string NodeType => "confirmation";

    /// <summary>
    /// The confirmation question to ask
    /// Example: "Are you sure you want to cancel your service?"
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; set; }

    /// <summary>
    /// Node ID to navigate to if user confirms (clicks Yes)
    /// </summary>
    [JsonPropertyName("yesNodeId")]
    public string YesNodeId { get; set; }

    /// <summary>
    /// Node ID to navigate to if user cancels (clicks No)
    /// </summary>
    [JsonPropertyName("noNodeId")]
    public string NoNodeId { get; set; }

    /// <summary>
    /// Optional variable to store confirmation result (true/false)
    /// </summary>
    [JsonPropertyName("resultVariableName")]
    public string ResultVariableName { get; set; }

    /// <summary>
    /// Custom text for Yes button (default: "Yes")
    /// </summary>
    [JsonPropertyName("yesButtonText")]
    public string YesButtonText { get; set; } = "Yes";

    /// <summary>
    /// Custom text for No button (default: "No")
    /// </summary>
    [JsonPropertyName("noButtonText")]
    public string NoButtonText { get; set; } = "No";
}

/// <summary>
/// An action node performs some backend operation.
/// Can call APIs, create database records, send emails, etc.
/// After the action completes, routes to the next node.
/// </summary>
public class ActionNodeDto : GuidedFlowNodeDto
{
    public override string NodeType => "action";

    /// <summary>
    /// Type of action: webhook, database, email, notification, custom
    /// </summary>
    [JsonPropertyName("actionType")]
    public string ActionType { get; set; }

    /// <summary>
    /// Action-specific configuration (JSON string)
    /// For webhook: {"method": "POST", "url": "...", "headers": {...}}
    /// For email: {"to": "...", "subject": "...", "template": "..."}
    /// For database: {"operation": "create|update|delete", "table": "...", "data": {...}}
    /// </summary>
    [JsonPropertyName("config")]
    public string Config { get; set; }

    /// <summary>
    /// Variable name to store the action result
    /// Allows passing action result to next nodes
    /// </summary>
    [JsonPropertyName("resultVariableName")]
    public string ResultVariableName { get; set; }

    /// <summary>
    /// Node ID to navigate to on success
    /// </summary>
    [JsonPropertyName("successNodeId")]
    public string SuccessNodeId { get; set; }

    /// <summary>
    /// Node ID to navigate to on failure
    /// If not specified, uses default error handling
    /// </summary>
    [JsonPropertyName("errorNodeId")]
    public string ErrorNodeId { get; set; }

    /// <summary>
    /// Message to show while action is executing
    /// </summary>
    [JsonPropertyName("executingMessage")]
    public string ExecutingMessage { get; set; } = "Processing...";

    /// <summary>
    /// Message to show on success
    /// </summary>
    [JsonPropertyName("successMessage")]
    public string SuccessMessage { get; set; }

    /// <summary>
    /// Whether to wait for action to complete before continuing
    /// If false, routes to successNodeId immediately (async execution)
    /// </summary>
    [JsonPropertyName("waitForCompletion")]
    public bool WaitForCompletion { get; set; } = true;
}

/// <summary>
/// An end node terminates the flow.
/// Used for: completion messages, end state, cleanup.
/// </summary>
public class EndNodeDto : GuidedFlowNodeDto
{
    public override string NodeType => "end";

    /// <summary>
    /// Final message to show when flow ends
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; set; }

    /// <summary>
    /// Exit status: success, cancelled, error
    /// Used for logging and analytics
    /// </summary>
    [JsonPropertyName("exitStatus")]
    public string ExitStatus { get; set; } = "success";

    /// <summary>
    /// Data to return when flow completes
    /// Collected variables to send back to the agent/caller
    /// </summary>
    [JsonPropertyName("returnVariables")]
    public List<string> ReturnVariables { get; set; } = new();
}

/// <summary>
/// Runtime state of a flow execution
/// Tracks where the user is in the flow and what data they've entered
/// </summary>
public class GuidedFlowExecutionContextDto
{
    /// <summary>
    /// ID of the flow being executed
    /// </summary>
    public string FlowId { get; set; }

    /// <summary>
    /// Current node being processed
    /// </summary>
    public string CurrentNodeId { get; set; }

    /// <summary>
    /// User's session variables collected throughout the flow
    /// Example: { "customerName": "John", "productType": "Windows", "urgency": "Emergency" }
    /// </summary>
    public Dictionary<string, object> Variables { get; set; } = new();

    /// <summary>
    /// History of nodes visited (for backtracking)
    /// </summary>
    public List<string> VisitedNodes { get; set; } = new();

    /// <summary>
    /// When the flow started
    /// </summary>
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the flow ended (null if still running)
    /// </summary>
    public DateTime? EndedAt { get; set; }

    /// <summary>
    /// Whether the flow has completed
    /// </summary>
    public bool IsComplete { get; set; }

    /// <summary>
    /// Error message if flow failed
    /// </summary>
    public string ErrorMessage { get; set; }
}
