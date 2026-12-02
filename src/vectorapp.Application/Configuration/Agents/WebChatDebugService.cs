using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using Abp.Dependency;
using Castle.Core.Logging;
using vectorapp.Chat;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Service for managing debug mode and collecting debug information
/// </summary>
public interface IWebChatDebugService : ITransientDependency
{
    /// <summary>
    /// Create a new debug context for this execution
    /// </summary>
    DebugContextDto CreateDebugContext(string userInput);

    /// <summary>
    /// Record condition evaluation results
    /// </summary>
    void RecordConditionEvaluation(DebugContextDto context, ConditionDto condition, bool result,
        object targetValue, string conditionValue);

    /// <summary>
    /// Record path execution
    /// </summary>
    void RecordPathExecution(DebugContextDto context, string pathName, string pathId);

    /// <summary>
    /// Record action execution
    /// </summary>
    void RecordActionExecution(DebugContextDto context, string actionType);

    /// <summary>
    /// Record detected intent (field collection, RAG, appointment, etc.)
    /// </summary>
    void RecordDetectedIntent(DebugContextDto context, string intent);

    /// <summary>
    /// Record path evaluation attempt
    /// </summary>
    void RecordPathEvaluation(DebugContextDto context, string pathName, bool passed, string failureReason = null);

    /// <summary>
    /// Record condition pass/fail
    /// </summary>
    void RecordConditionResult(DebugContextDto context, bool passed);

    /// <summary>
    /// Record warning or issue
    /// </summary>
    void RecordWarning(DebugContextDto context, string warning);

    /// <summary>
    /// Finalize debug context and create metadata DTO
    /// </summary>
    DebugMetadataDto FinalizeDebugContext(DebugContextDto context, string sessionState,
        Dictionary<string, string> collectedFields, string currentFieldName, Dictionary<string, object> contextDict);

    /// <summary>
    /// Get complete session debug information
    /// </summary>
    SessionDebugInfoDto GetSessionDebugInfo(ChatSession chatSession);
}

/// <summary>
/// Internal context for collecting debug information during execution
/// </summary>
public class DebugContextDto
{
    public string UserInput { get; set; }
    public DateTime StartTime { get; set; }
    public Stopwatch ExecutionTimer { get; set; }
    public string ProcessedInput { get; set; }
    public List<ConditionEvaluationDto> ConditionEvaluations { get; set; } = new();
    public List<string> ActionsExecuted { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public string ExecutedPathName { get; set; }
    public string ExecutedPathId { get; set; }
    public string DetectedIntent { get; set; }
    public List<string> PathsEvaluated { get; set; } = new();
    public string FailureReason { get; set; }
    public int ConditionsPassed { get; set; }
    public int ConditionsFailed { get; set; }
}

public class WebChatDebugService : IWebChatDebugService
{
    public ILogger Logger { get; set; } = NullLogger.Instance;

    private bool _debugMode = true; // Can be set via configuration

    public DebugContextDto CreateDebugContext(string userInput)
    {
        return new DebugContextDto
        {
            UserInput = userInput,
            StartTime = DateTime.UtcNow,
            ExecutionTimer = Stopwatch.StartNew()
        };
    }

    public void RecordConditionEvaluation(DebugContextDto context, ConditionDto condition, bool result,
        object targetValue, string conditionValue)
    {
        if (context == null) return;

        var evaluation = new ConditionEvaluationDto
        {
            Type = condition.Type,
            Target = condition.Target,
            Value = targetValue?.ToString() ?? "null",
            ConditionValue = conditionValue,
            Result = result,
            Operator = condition.Operator ?? "and"
        };

        context.ConditionEvaluations.Add(evaluation);
        Logger.Debug($"Condition evaluated: {condition.Type} on {condition.Target} = {result}");
    }

    public void RecordPathExecution(DebugContextDto context, string pathName, string pathId)
    {
        if (context == null) return;

        context.ExecutedPathName = pathName;
        context.ExecutedPathId = pathId;
        Logger.Debug($"Path executed: {pathName} ({pathId})");
    }

    public void RecordActionExecution(DebugContextDto context, string actionType)
    {
        if (context == null) return;

        context.ActionsExecuted.Add(actionType);
        Logger.Debug($"Action executed: {actionType}");
    }

    public void RecordDetectedIntent(DebugContextDto context, string intent)
    {
        if (context == null) return;

        context.DetectedIntent = intent;
        Logger.Debug($"Detected intent: {intent}");
    }

    public void RecordPathEvaluation(DebugContextDto context, string pathName, bool passed, string failureReason = null)
    {
        if (context == null) return;

        context.PathsEvaluated.Add($"{pathName} ({(passed ? "passed" : "failed")})");

        if (!passed)
        {
            context.FailureReason = failureReason ?? "Conditions not met";
        }

        Logger.Debug($"Path '{pathName}' evaluated: {(passed ? "PASSED" : "FAILED")} {(failureReason != null ? $"- {failureReason}" : "")}");
    }

    public void RecordConditionResult(DebugContextDto context, bool passed)
    {
        if (context == null) return;

        if (passed)
            context.ConditionsPassed++;
        else
            context.ConditionsFailed++;

        Logger.Debug($"Condition result: {(passed ? "PASS" : "FAIL")} (Total: {context.ConditionsPassed}P, {context.ConditionsFailed}F)");
    }

    public void RecordWarning(DebugContextDto context, string warning)
    {
        if (context == null) return;

        context.Warnings.Add(warning);
        Logger.Warn($"Debug warning: {warning}");
    }

    public DebugMetadataDto FinalizeDebugContext(DebugContextDto context, string sessionState,
        Dictionary<string, string> collectedFields, string currentFieldName, Dictionary<string, object> contextDict)
    {
        if (context == null)
            return null;

        context.ExecutionTimer.Stop();

        var logicSummary = $"Intent: {context.DetectedIntent ?? "unknown"} | " +
                          $"Paths evaluated: {context.PathsEvaluated.Count} | " +
                          $"Conditions: {context.ConditionsPassed}P/{context.ConditionsFailed}F | " +
                          $"Executed path: '{context.ExecutedPathName}' | " +
                          $"Actions: {context.ActionsExecuted.Count}";

        // Build detailed execution flow
        var executionFlow = new List<string>
        {
            $"[INTENT] {context.DetectedIntent ?? "unknown"}",
            $"[INPUT] {context.UserInput}",
        };

        executionFlow.AddRange(context.PathsEvaluated.Select(p => $"[PATH] {p}"));
        executionFlow.AddRange(context.ConditionEvaluations.Select(c =>
            $"[CONDITION] {c.Type}({c.Target}) = {c.Result}"));
        executionFlow.AddRange(context.ActionsExecuted.Select(a => $"[ACTION] {a}"));
        executionFlow.AddRange(context.Warnings.Select(w => $"[WARNING] {w}"));

        // Determine error reason if execution failed
        var failureReason = context.FailureReason;
        if (sessionState == "routing_failed" && string.IsNullOrEmpty(failureReason))
        {
            if (context.PathsEvaluated.Count == 0)
                failureReason = "No paths available to evaluate";
            else if (context.ConditionsFailed > 0 && context.ConditionsPassed == 0)
                failureReason = "All conditions failed";
            else
                failureReason = "No matching logic paths found";
        }

        return new DebugMetadataDto
        {
            IsDebugMode = _debugMode,
            Timestamp = context.StartTime,
            ExecutionTimeMs = context.ExecutionTimer.ElapsedMilliseconds,
            ExecutedPath = context.ExecutedPathName,
            ConditionsEvaluated = context.ConditionEvaluations,
            ActionsExecuted = context.ActionsExecuted,
            CollectedFields = collectedFields ?? new(),
            CurrentFieldName = currentFieldName,
            SessionState = sessionState,
            Context = SanitizeContext(contextDict),
            Warnings = context.Warnings,
            ProcessedInput = context.ProcessedInput,
            LogicSummary = logicSummary,
            DetectedIntent = context.DetectedIntent,
            PathsEvaluated = context.PathsEvaluated,
            ConditionsPassed = context.ConditionsPassed,
            ConditionsFailed = context.ConditionsFailed,
            ExecutionFlow = executionFlow,
            FailureReason = failureReason
        };
    }

    public SessionDebugInfoDto GetSessionDebugInfo(ChatSession chatSession)
    {
        if (chatSession == null)
            return null;

        var now = DateTime.UtcNow;
        var duration = (long)(now - chatSession.CreationTime).TotalSeconds;

        // Parse collected fields from new CollectedFieldsJson field (with fallback to legacy AppointmentNotes)
        Dictionary<string, string> collectedFields = new();
        if (!string.IsNullOrEmpty(chatSession.CollectedFieldsJson))
        {
            try
            {
                collectedFields = JsonSerializer.Deserialize<Dictionary<string, string>>(
                    chatSession.CollectedFieldsJson) ?? new();
            }
            catch
            {
                // Ignore parse errors
            }
        }
        else if (!string.IsNullOrEmpty(chatSession.AppointmentNotes))
        {
            try
            {
                collectedFields = JsonSerializer.Deserialize<Dictionary<string, string>>(
                    chatSession.AppointmentNotes) ?? new();
            }
            catch
            {
                // Ignore parse errors
            }
        }

        // Determine session state based on path context
        var sessionState = "active";
        if (!string.IsNullOrEmpty(chatSession.AppointmentStatus))
        {
            if (chatSession.AppointmentStatus.Contains("complete", StringComparison.OrdinalIgnoreCase))
                sessionState = "completed";
            else if (chatSession.AppointmentStatus.Contains("collecting", StringComparison.OrdinalIgnoreCase))
                sessionState = "collecting";
        }

        var sessionInfo = new SessionDebugInfoDto
        {
            SessionId = chatSession.Id,
            CreatedAt = chatSession.CreationTime,
            LastActivityAt = chatSession.LastActivityAt != default(DateTime) ? chatSession.LastActivityAt : DateTime.UtcNow,
            DurationSeconds = duration,
            State = sessionState,
            ActivePath = chatSession.ActivePathId ?? chatSession.AppointmentStatus,
            Customer = new CustomerInfoDto
            {
                Name = chatSession.Name,
                Email = chatSession.Email,
                Phone = chatSession.Phone,
                PostalCode = chatSession.PostalCode,
                County = chatSession.County,
                AppointmentStatus = chatSession.AppointmentStatus
            },
            CollectedFields = collectedFields,
            Metrics = new SessionMetricsDto
            {
                TotalExecutions = 1, // Would need to track in ChatSession if more detail wanted
                PathsExecuted = new List<string>
                {
                    chatSession.ActivePathId ?? chatSession.AppointmentStatus ?? "none"
                }
            }
        };

        return sessionInfo;
    }

    /// <summary>
    /// Remove sensitive data from context for debug display
    /// </summary>
    private Dictionary<string, object> SanitizeContext(Dictionary<string, object> context)
    {
        if (context == null)
            return new();

        var sanitized = new Dictionary<string, object>();

        // Only include safe fields for debugging
        var safeFields = new[]
        {
            "sessionId", "datasetId", "datasetName", "timestamp",
            "userInput", "userInputLower", "activePath", "activePathName", "currentFieldIndex",
            "collectedFields",
            "customerName", "customerEmail", "customerPhone",
            "postalCode", "county", "appointmentStatus",
            "sessionDurationMinutes", "isReturningCustomer"
        };

        foreach (var key in safeFields)
        {
            if (context.TryGetValue(key, out var value))
            {
                sanitized[key] = value;
            }
        }

        return sanitized;
    }
}
