using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Debug metadata included in responses when debug mode is enabled
/// </summary>
public class DebugMetadataDto
{
    /// <summary>
    /// Whether debug mode is active
    /// </summary>
    [JsonPropertyName("isDebugMode")]
    public bool IsDebugMode { get; set; }

    /// <summary>
    /// Current execution timestamp
    /// </summary>
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Execution time in milliseconds
    /// </summary>
    [JsonPropertyName("executionTimeMs")]
    public long ExecutionTimeMs { get; set; }

    /// <summary>
    /// Which path was executed
    /// </summary>
    [JsonPropertyName("executedPath")]
    public string ExecutedPath { get; set; }

    /// <summary>
    /// Conditions that were evaluated and their results
    /// </summary>
    [JsonPropertyName("conditionsEvaluated")]
    public List<ConditionEvaluationDto> ConditionsEvaluated { get; set; } = new();

    /// <summary>
    /// Actions that were executed
    /// </summary>
    [JsonPropertyName("actionsExecuted")]
    public List<string> ActionsExecuted { get; set; } = new();

    /// <summary>
    /// Currently collected field values (partial data)
    /// </summary>
    [JsonPropertyName("collectedFields")]
    public Dictionary<string, string> CollectedFields { get; set; } = new();

    /// <summary>
    /// Name of the next field being prompted
    /// </summary>
    [JsonPropertyName("currentFieldName")]
    public string CurrentFieldName { get; set; }

    /// <summary>
    /// Session state: "routing", "field_collecting", "rag_search", "complete"
    /// </summary>
    [JsonPropertyName("sessionState")]
    public string SessionState { get; set; }

    /// <summary>
    /// Session context dictionary (limited, for debugging)
    /// </summary>
    [JsonPropertyName("context")]
    public Dictionary<string, object> Context { get; set; } = new();

    /// <summary>
    /// Any errors or warnings during execution
    /// </summary>
    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// User input after any transformations
    /// </summary>
    [JsonPropertyName("processedInput")]
    public string ProcessedInput { get; set; }

    /// <summary>
    /// Logic evaluation summary
    /// </summary>
    [JsonPropertyName("logicSummary")]
    public string LogicSummary { get; set; }

    /// <summary>
    /// Detected intent (field_collection, rag_search, appointment, etc.)
    /// </summary>
    [JsonPropertyName("detectedIntent")]
    public string DetectedIntent { get; set; }

    /// <summary>
    /// All paths evaluated during this execution
    /// </summary>
    [JsonPropertyName("pathsEvaluated")]
    public List<string> PathsEvaluated { get; set; } = new();

    /// <summary>
    /// Number of conditions that passed
    /// </summary>
    [JsonPropertyName("conditionsPassed")]
    public int ConditionsPassed { get; set; }

    /// <summary>
    /// Number of conditions that failed
    /// </summary>
    [JsonPropertyName("conditionsFailed")]
    public int ConditionsFailed { get; set; }

    /// <summary>
    /// Detailed execution flow for tracing
    /// </summary>
    [JsonPropertyName("executionFlow")]
    public List<string> ExecutionFlow { get; set; } = new();

    /// <summary>
    /// Why execution failed (if it did)
    /// </summary>
    [JsonPropertyName("failureReason")]
    public string FailureReason { get; set; }

    /// <summary>
    /// Active path ID (topic or agent-logic path)
    /// </summary>
    [JsonPropertyName("activePathId")]
    public string ActivePathId { get; set; }

    /// <summary>
    /// Active path display name
    /// </summary>
    [JsonPropertyName("activePathName")]
    public string ActivePathName { get; set; }

    /// <summary>
    /// Current field/step index when collecting
    /// </summary>
    [JsonPropertyName("currentFieldIndex")]
    public int? CurrentFieldIndex { get; set; }
}

/// <summary>
/// Result of evaluating a single condition during debug
/// </summary>
public class ConditionEvaluationDto
{
    /// <summary>
    /// Condition type (in, contains, equals, etc.)
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; }

    /// <summary>
    /// What was being tested (userInput, customername, etc.)
    /// </summary>
    [JsonPropertyName("target")]
    public string Target { get; set; }

    /// <summary>
    /// The value being tested
    /// </summary>
    [JsonPropertyName("value")]
    public string Value { get; set; }

    /// <summary>
    /// The condition value (what it's compared against)
    /// </summary>
    [JsonPropertyName("conditionValue")]
    public string ConditionValue { get; set; }

    /// <summary>
    /// Whether the condition matched
    /// </summary>
    [JsonPropertyName("result")]
    public bool Result { get; set; }

    /// <summary>
    /// Operator for combining with next condition (and/or)
    /// </summary>
    [JsonPropertyName("operator")]
    public string Operator { get; set; }
}

/// <summary>
/// Complete session debug information
/// Retrieved via /api/chat/session/{id}/debug
/// </summary>
public class SessionDebugInfoDto
{
    /// <summary>
    /// Session ID
    /// </summary>
    [JsonPropertyName("sessionId")]
    public Guid SessionId { get; set; }

    /// <summary>
    /// Session creation time
    /// </summary>
    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Last activity time
    /// </summary>
    [JsonPropertyName("lastActivityAt")]
    public DateTime LastActivityAt { get; set; }

    /// <summary>
    /// Session duration in seconds
    /// </summary>
    [JsonPropertyName("durationSeconds")]
    public long DurationSeconds { get; set; }

    /// <summary>
    /// Current session state
    /// </summary>
    [JsonPropertyName("state")]
    public string State { get; set; }

    /// <summary>
    /// Active path (which path is currently being executed)
    /// </summary>
    [JsonPropertyName("activePath")]
    public string ActivePath { get; set; }

    /// <summary>
    /// Active path ID (the ID of the currently executing path for state tracking)
    /// </summary>
    [JsonPropertyName("activePathId")]
    public string ActivePathId { get; set; }

    /// <summary>
    /// Active path name (display name of the currently executing path)
    /// </summary>
    [JsonPropertyName("activePathName")]
    public string ActivePathName { get; set; }

    /// <summary>
    /// Current field index (position in field collection, 0-based)
    /// </summary>
    [JsonPropertyName("currentFieldIndex")]
    public int? CurrentFieldIndex { get; set; }

    /// <summary>
    /// Collected fields data as JSON string (for detailed inspection)
    /// </summary>
    [JsonPropertyName("collectedFieldsJson")]
    public string CollectedFieldsJson { get; set; }

    /// <summary>
    /// Customer information
    /// </summary>
    [JsonPropertyName("customer")]
    public CustomerInfoDto Customer { get; set; }

    /// <summary>
    /// Fields collected so far
    /// </summary>
    [JsonPropertyName("collectedFields")]
    public Dictionary<string, string> CollectedFields { get; set; }

    /// <summary>
    /// All messages in the conversation
    /// </summary>
    [JsonPropertyName("messages")]
    public List<MessageDebugDto> Messages { get; set; } = new();

    /// <summary>
    /// State transitions during this session
    /// </summary>
    [JsonPropertyName("stateTransitions")]
    public List<StateTransitionDto> StateTransitions { get; set; } = new();

    /// <summary>
    /// Performance metrics
    /// </summary>
    [JsonPropertyName("metrics")]
    public SessionMetricsDto Metrics { get; set; }
}

/// <summary>
/// Customer information in debug context
/// </summary>
public class CustomerInfoDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("email")]
    public string Email { get; set; }

    [JsonPropertyName("phone")]
    public string Phone { get; set; }

    [JsonPropertyName("postalCode")]
    public string PostalCode { get; set; }

    [JsonPropertyName("county")]
    public string County { get; set; }

    [JsonPropertyName("appointmentStatus")]
    public string AppointmentStatus { get; set; }
}

/// <summary>
/// Single message in session debug
/// </summary>
public class MessageDebugDto
{
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }

    [JsonPropertyName("sender")]
    public string Sender { get; set; } // "user" or "bot"

    [JsonPropertyName("text")]
    public string Text { get; set; }

    [JsonPropertyName("executedPath")]
    public string ExecutedPath { get; set; }

    [JsonPropertyName("executionTimeMs")]
    public long ExecutionTimeMs { get; set; }

    [JsonPropertyName("fieldsCollectedThisTurn")]
    public Dictionary<string, string> FieldsCollectedThisTurn { get; set; }
}

/// <summary>
/// State transition in session
/// </summary>
public class StateTransitionDto
{
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }

    [JsonPropertyName("fromState")]
    public string FromState { get; set; }

    [JsonPropertyName("toState")]
    public string ToState { get; set; }

    [JsonPropertyName("reason")]
    public string Reason { get; set; }

    [JsonPropertyName("pathId")]
    public string PathId { get; set; }
}

/// <summary>
/// Performance metrics for the session
/// </summary>
public class SessionMetricsDto
{
    [JsonPropertyName("totalExecutions")]
    public int TotalExecutions { get; set; }

    [JsonPropertyName("averageExecutionTimeMs")]
    public double AverageExecutionTimeMs { get; set; }

    [JsonPropertyName("slowestExecutionMs")]
    public long SlowestExecutionMs { get; set; }

    [JsonPropertyName("fastestExecutionMs")]
    public long FastestExecutionMs { get; set; }

    [JsonPropertyName("pathsExecuted")]
    public List<string> PathsExecuted { get; set; } = new();

    [JsonPropertyName("conditionsEvaluated")]
    public int ConditionsEvaluated { get; set; }

    [JsonPropertyName("errorsEncountered")]
    public int ErrorsEncountered { get; set; }
}
