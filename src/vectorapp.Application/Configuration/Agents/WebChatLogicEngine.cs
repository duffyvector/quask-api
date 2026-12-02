using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.UI;
using Castle.Core.Logging;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Declarative logic engine for WebChat agents.
/// Processes JSON-based logic configurations to route and execute agent operations.
/// </summary>
public interface IWebChatLogicEngine : ITransientDependency
{
    /// <summary>
    /// Evaluates a logic configuration against user input and context
    /// </summary>
    Task<DecisionPathExecutionResult> EvaluateLogicAsync(
        WebChatAgentLogicDto logic,
        string userInput,
        Dictionary<string, object> context = null,
        DebugContextDto debugContext = null);

    /// <summary>
    /// Executes a specific action
    /// </summary>
    Task<ActionExecutionResult> ExecuteActionAsync(
        ActionDto action,
        Dictionary<string, object> variables,
        object actionHandler);

    /// <summary>
    /// Evaluates a condition against context
    /// </summary>
    bool EvaluateCondition(ConditionDto condition, string userInput, Dictionary<string, object> context);
}

/// <summary>
/// Result of evaluating and executing decision paths
/// </summary>
public class DecisionPathExecutionResult
{
    /// <summary>
    /// The path that was executed (if any)
    /// </summary>
    public DecisionPathDto ExecutedPath { get; set; }

    /// <summary>
    /// Variables accumulated during execution
    /// </summary>
    public Dictionary<string, object> Variables { get; set; } = new();

    /// <summary>
    /// Results from each action executed
    /// </summary>
    public List<ActionExecutionResult> ActionResults { get; set; } = new();

    /// <summary>
    /// Whether execution was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Error message if execution failed
    /// </summary>
    public string ErrorMessage { get; set; }
}

/// <summary>
/// Result of executing a single action
/// </summary>
public class ActionExecutionResult
{
    /// <summary>
    /// The action that was executed
    /// </summary>
    public ActionDto Action { get; set; }

    /// <summary>
    /// Whether the action succeeded
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Data returned from the action
    /// </summary>
    public object Result { get; set; }

    /// <summary>
    /// Error message if action failed
    /// </summary>
    public string ErrorMessage { get; set; }
}

public class WebChatLogicEngine : IWebChatLogicEngine
{
    public ILogger Logger { get; set; } = NullLogger.Instance;
    private readonly IWebChatDebugService _debugService;

    public WebChatLogicEngine(IWebChatDebugService debugService)
    {
        _debugService = debugService;
    }

    public async Task<DecisionPathExecutionResult> EvaluateLogicAsync(
        WebChatAgentLogicDto logic,
        string userInput,
        Dictionary<string, object> context = null,
        DebugContextDto debugContext = null)
    {
        // Create debug context if not provided
        if (debugContext == null)
        {
            debugContext = _debugService.CreateDebugContext(userInput);
        }

        var result = new DecisionPathExecutionResult
        {
            Variables = context ?? new Dictionary<string, object>()
        };

        try
        {
            if (logic == null || logic.Paths == null || logic.Paths.Count == 0)
            {
                result.Success = false;
                result.ErrorMessage = "No paths defined in logic configuration";
                _debugService?.RecordWarning(debugContext, "No paths defined in logic configuration");
                return result;
            }

            // Add user input to context
            result.Variables["userInput"] = userInput;
            result.Variables["userInputLower"] = userInput?.ToLower() ?? string.Empty;

            Logger.Info($"Evaluating logic '{logic.Name}' for input: {userInput}");

            // Check if we're in an active field collection path
            // If so, prioritize continuing that path instead of re-evaluating all paths
            if (context != null &&
                context.TryGetValue("activePath", out var activePath) &&
                activePath != null &&
                !string.IsNullOrEmpty(activePath.ToString()))
            {
                var activePathId = activePath.ToString();
                var activeFieldCollectionPath = logic.Paths.FirstOrDefault(p =>
                    p.Id == activePathId &&
                    p.Actions?.Any(a => a.Type?.ToLower() == "fieldcollection") == true);

                if (activeFieldCollectionPath != null)
                {
                    Logger.Info($"Active field collection path detected: {activeFieldCollectionPath.Name} (ID: {activePathId}). Continuing field collection...");

                    if (await EvaluateAndExecutePathAsync(activeFieldCollectionPath, userInput, result, debugContext))
                    {
                        Logger.Info($"Active path '{activeFieldCollectionPath.Name}' executed successfully");
                        result.Success = true;
                        return result;
                    }

                    Logger.Warn($"Active field collection path failed to execute. Falling back to normal path evaluation.");
                }
            }

            // Evaluate paths in order until one matches
            foreach (var path in logic.Paths)
            {
                if (await EvaluateAndExecutePathAsync(path, userInput, result, debugContext))
                {
                    Logger.Info($"Path '{path.Name}' matched and executed successfully");
                    result.Success = true;
                    return result;
                }
            }

            // If no path matched, try fallback
            if (logic.Fallback != null)
            {
                Logger.Info("No paths matched, executing fallback path");
                _debugService?.RecordPathEvaluation(debugContext, "Fallback Path", false, "Main paths exhausted, trying fallback");

                if (await EvaluateAndExecutePathAsync(logic.Fallback, userInput, result, debugContext))
                {
                    result.Success = true;
                    result.ExecutedPath = logic.Fallback;
                    _debugService?.RecordPathEvaluation(debugContext, "Fallback Path", true, null);
                    return result;
                }
            }

            result.Success = false;
            result.ErrorMessage = "No matching paths found and no fallback defined";
            _debugService?.RecordWarning(debugContext, "No matching paths found and no fallback defined");
            return result;
        }
        catch (Exception ex)
        {
            Logger.Error($"Error evaluating logic: {ex.Message}", ex);
            result.Success = false;
            result.ErrorMessage = ex.Message;
            _debugService?.RecordWarning(debugContext, $"Exception during logic evaluation: {ex.Message}");
            return result;
        }
    }

    /// <summary>
    /// Evaluates conditions and executes actions for a path
    /// </summary>
    private async Task<bool> EvaluateAndExecutePathAsync(
        DecisionPathDto path,
        string userInput,
        DecisionPathExecutionResult result,
        DebugContextDto debugContext = null)
    {
        try
        {
            // If no conditions, path always executes
            if (path.Conditions == null || path.Conditions.Count == 0)
            {
                _debugService?.RecordPathEvaluation(
                    debugContext,
                    path.Name ?? "unnamed",
                    true,
                    "No conditions - path always executes");

                _debugService?.RecordDetectedIntent(debugContext, DetermineIntent(path));

                return await ExecutePathActionsAsync(path, userInput, result, debugContext);
            }

            // Evaluate all conditions
            if (!EvaluateConditionGroup(path.Conditions, userInput, result.Variables, debugContext))
            {
                _debugService?.RecordPathEvaluation(
                    debugContext,
                    path.Name ?? "unnamed",
                    false,
                    "Conditions not met");
                return false;
            }

            // Path matched - record and execute
            _debugService?.RecordPathEvaluation(
                debugContext,
                path.Name ?? "unnamed",
                true,
                null);

            _debugService?.RecordDetectedIntent(debugContext, DetermineIntent(path));

            // Conditions met, execute actions
            return await ExecutePathActionsAsync(path, userInput, result, debugContext);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error evaluating path '{path.Name}': {ex.Message}");
            _debugService?.RecordPathEvaluation(
                debugContext,
                path.Name ?? "unnamed",
                false,
                $"Exception: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Evaluates a group of conditions
    /// </summary>
    private bool EvaluateConditionGroup(
        List<ConditionDto> conditions,
        string userInput,
        Dictionary<string, object> context,
        DebugContextDto debugContext = null)
    {
        if (conditions == null || conditions.Count == 0)
            return true;

        bool result = EvaluateCondition(conditions[0], userInput, context);
        _debugService?.RecordConditionResult(debugContext, result);

        for (int i = 1; i < conditions.Count; i++)
        {
            var condition = conditions[i];
            var previousOperator = conditions[i - 1].Operator?.ToLower() ?? "and";
            var conditionResult = EvaluateCondition(condition, userInput, context);
            _debugService?.RecordConditionResult(debugContext, conditionResult);

            result = previousOperator == "or" ? result || conditionResult : result && conditionResult;
        }

        return result;
    }

    public bool EvaluateCondition(ConditionDto condition, string userInput, Dictionary<string, object> context)
    {
        try
        {
            var conditionType = condition.Type?.ToLower() ?? "contains";
            var target = condition.Target?.ToLower() ?? "userinput";
            var value = GetTargetValue(target, userInput, context);
            var conditionValue = condition.Value; // Now a string

            bool result = conditionType switch
            {
                "contains" => value != null && value.ToString().Contains(conditionValue ?? string.Empty, StringComparison.OrdinalIgnoreCase),

                "matches" => RegexMatch(value?.ToString() ?? string.Empty, conditionValue ?? string.Empty),

                "equals" => string.Equals(value?.ToString() ?? string.Empty, conditionValue ?? string.Empty, StringComparison.OrdinalIgnoreCase),

                "greaterThan" => CompareNumbers(value, conditionValue) > 0,

                "lessThan" => CompareNumbers(value, conditionValue) < 0,

                "hasproperty" => HasProperty(value, conditionValue),

                "in" => IsInListContains(value?.ToString() ?? string.Empty, ParseStringArrayValue(conditionValue)),

                "startswith" => value != null && value.ToString().StartsWith(conditionValue ?? string.Empty, StringComparison.OrdinalIgnoreCase),

                "endswith" => value != null && value.ToString().EndsWith(conditionValue ?? string.Empty, StringComparison.OrdinalIgnoreCase),

                _ => false
            };

            if (condition.Negate)
                result = !result;

            return result;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error evaluating condition: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Parses a string value that might be a JSON array
    /// </summary>
    private List<object> ParseStringArrayValue(string value)
    {
        if (string.IsNullOrEmpty(value))
            return new List<object>();

        try
        {
            // If it looks like JSON array, try to parse it
            if (value.TrimStart().StartsWith("["))
            {
                return JsonSerializer.Deserialize<List<object>>(value) ?? new List<object>();
            }

            // Otherwise treat as comma-separated values
            return value.Split(',').Select(v => (object)v.Trim()).ToList();
        }
        catch
        {
            return new List<object> { value };
        }
    }

    /// <summary>
    /// Gets the value to test based on condition target
    /// </summary>
    private object GetTargetValue(string target, string userInput, Dictionary<string, object> context)
    {
        return target switch
        {
            "userinput" => userInput,
            "userinputlower" => userInput?.ToLower(),
            "context" => context,
            "time" => DateTime.UtcNow,
            "userdata" => context?.TryGetValue("userData", out var ud) == true ? ud : null,
            "sessionstarttime" => context?.TryGetValue("sessionStartTime", out var sst) == true ? sst : null,
            "sessionduration" => context?.TryGetValue("sessionDurationMinutes", out var sd) == true ? sd : null,
            "customername" => context?.TryGetValue("customerName", out var cn) == true ? cn : null,
            "customeremail" => context?.TryGetValue("customerEmail", out var ce) == true ? ce : null,
            "customerphone" => context?.TryGetValue("customerPhone", out var cp) == true ? cp : null,
            "postalcode" => context?.TryGetValue("postalCode", out var pc) == true ? pc : null,
            "county" => context?.TryGetValue("county", out var c) == true ? c : null,
            "appointmentstatus" => context?.TryGetValue("appointmentStatus", out var as_) == true ? as_ : null,
            "returningcustomer" => context?.TryGetValue("isReturningCustomer", out var rc) == true ? rc : null,
            "lastactivitytime" => context?.TryGetValue("lastActivityTime", out var lat) == true ? lat : null,
            _ => context?.TryGetValue(target, out var val) == true ? val : null
        };
    }

    /// <summary>
    /// Performs regex matching
    /// </summary>
    private bool RegexMatch(string input, string pattern)
    {
        try
        {
            return System.Text.RegularExpressions.Regex.IsMatch(input, pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Compares two numeric values
    /// </summary>
    private int CompareNumbers(object left, object right)
    {
        if (!decimal.TryParse(left?.ToString(), out var leftNum) || !decimal.TryParse(right?.ToString(), out var rightNum))
            return 0;

        return leftNum.CompareTo(rightNum);
    }

    /// <summary>
    /// Checks if value has a property
    /// </summary>
    private bool HasProperty(object value, string propertyName)
    {
        if (value == null)
            return false;

        if (value is Dictionary<string, object> dict)
            return dict.ContainsKey(propertyName);

        var property = value.GetType().GetProperty(propertyName);
        return property != null;
    }

    /// <summary>
    /// Checks if value is in a list (exact match)
    /// </summary>
    private bool IsInList(string value, List<object> list)
    {
        return list?.Any(item => string.Equals(value, item?.ToString(), StringComparison.OrdinalIgnoreCase)) ?? false;
    }

    /// <summary>
    /// Checks if value contains any item from the list (keyword matching)
    /// Used for routing based on keywords in user input
    /// Example: "will you schedule an appointment?" contains "schedule" → TRUE
    /// </summary>
    private bool IsInListContains(string value, List<object> list)
    {
        if (string.IsNullOrEmpty(value) || list == null || list.Count == 0)
            return false;

        return list.Any(item =>
            !string.IsNullOrEmpty(item?.ToString()) &&
            value.Contains(item.ToString(), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Executes all actions in a path
    /// </summary>
    private async Task<bool> ExecutePathActionsAsync(
        DecisionPathDto path,
        string userInput,
        DecisionPathExecutionResult result,
        DebugContextDto debugContext = null)
    {
        if (path.Actions == null || path.Actions.Count == 0)
        {
            // Check nested paths
            if (path.NestedPaths != null && path.NestedPaths.Count > 0)
            {
                foreach (var nestedPath in path.NestedPaths)
                {
                    if (await EvaluateAndExecutePathAsync(nestedPath, userInput, result, debugContext))
                    {
                        result.ExecutedPath = nestedPath;
                        return true;
                    }
                }
            }

            result.ExecutedPath = path;
            return true;
        }

        foreach (var action in path.Actions)
        {
            try
            {
                _debugService?.RecordActionExecution(debugContext, action.Type ?? "unknown");

                // Note: We return action results but don't execute here
                // Actual execution happens in WebChatAgentExecutor
                var actionResult = new ActionExecutionResult
                {
                    Action = action,
                    Success = true
                };

                result.ActionResults.Add(actionResult);

                // Store action in variables for later processing
                if (!string.IsNullOrEmpty(action.OutputVar))
                {
                    result.Variables[action.OutputVar] = action;
                }
            }
            catch (Exception ex)
            {
                if (action.StopOnError)
                {
                    _debugService?.RecordWarning(debugContext, $"Action failed and StopOnError is set: {ex.Message}");
                    throw;
                }

                Logger.Warn($"Error executing action: {ex.Message}");
                _debugService?.RecordWarning(debugContext, $"Action warning: {ex.Message}");
            }
        }

        result.ExecutedPath = path;
        return true;
    }

    /// <summary>
    /// Determines the intent based on the first action in the path
    /// </summary>
    private string DetermineIntent(DecisionPathDto path)
    {
        if (path == null || path.Actions == null || path.Actions.Count == 0)
            return "unknown";

        var firstAction = path.Actions.FirstOrDefault();
        if (firstAction == null)
            return "unknown";

        return firstAction.Type?.ToLower() switch
        {
            "fieldcollection" => "field_collection",
            "rag" => "rag_search",
            "appointment" => "appointment",
            "redirect" => "redirect",
            "transform" => "transform",
            "aggregate" => "aggregate",
            _ => firstAction.Type ?? "unknown"
        };
    }

    public async Task<ActionExecutionResult> ExecuteActionAsync(
        ActionDto action,
        Dictionary<string, object> variables,
        object actionHandler)
    {
        var result = new ActionExecutionResult { Action = action };

        try
        {
            var actionType = action.Type?.ToLower() ?? "rag";

            result = actionType.ToLower() switch
            {
                "rag" => await ExecuteRagActionAsync(action, variables, actionHandler),
                "appointment" => await ExecuteAppointmentActionAsync(action, variables, actionHandler),
                "fieldcollection" => await ExecuteFieldCollectionActionAsync(action, variables, actionHandler),
                "image_classify" => await ExecuteImageClassifyActionAsync(action, variables, actionHandler),
                "redirect" => ExecuteRedirectAction(action, variables),
                "transform" => ExecuteTransformAction(action, variables),
                "aggregate" => ExecuteAggregateAction(action, variables),
                _ => new ActionExecutionResult { Success = false, ErrorMessage = $"Unknown action type: {actionType}" }
            };

            return result;
        }
        catch (Exception ex)
        {
            Logger.Error($"Error executing action: {ex.Message}", ex);
            result.Success = false;
            result.ErrorMessage = ex.Message;
            return result;
        }
    }

    private async Task<ActionExecutionResult> ExecuteRagActionAsync(ActionDto action, Dictionary<string, object> variables, object actionHandler)
    {
        var config = DeserializeConfig<RagActionConfigDto>(action.Config);

        // The actual RAG execution will happen in WebChatAgentExecutor
        // Here we just prepare the action for execution
        return new ActionExecutionResult
        {
            Success = true,
            Result = config
        };
    }

    private async Task<ActionExecutionResult> ExecuteAppointmentActionAsync(ActionDto action, Dictionary<string, object> variables, object actionHandler)
    {
        var config = DeserializeConfig<AppointmentActionConfigDto>(action.Config);

        // The actual appointment handling will happen in WebChatAgentExecutor
        return new ActionExecutionResult
        {
            Success = true,
            Result = config
        };
    }

    private async Task<ActionExecutionResult> ExecuteFieldCollectionActionAsync(ActionDto action, Dictionary<string, object> variables, object actionHandler)
    {
        var config = DeserializeConfig<FieldCollectionActionConfigDto>(action.Config);

        // The actual field collection handling will happen in WebChatAgentExecutorV2
        return new ActionExecutionResult
        {
            Success = true,
            Result = config
        };
    }

    private async Task<ActionExecutionResult> ExecuteImageClassifyActionAsync(ActionDto action, Dictionary<string, object> variables, object actionHandler)
    {
        try
        {
            var config = DeserializeConfig<ImageClassifyActionConfigDto>(action.Config);

            // The actual classification will happen in WebChatAgentExecutorV2
            // This method just validates the config and prepares it for execution
            if (string.IsNullOrWhiteSpace(config.ClassificationDomain))
            {
                return new ActionExecutionResult
                {
                    Success = false,
                    ErrorMessage = "Classification domain is required"
                };
            }

            return new ActionExecutionResult
            {
                Success = true,
                Result = config
            };
        }
        catch (Exception ex)
        {
            return new ActionExecutionResult
            {
                Success = false,
                ErrorMessage = $"Error preparing image classification: {ex.Message}"
            };
        }
    }

    private ActionExecutionResult ExecuteRedirectAction(ActionDto action, Dictionary<string, object> variables)
    {
        var config = DeserializeConfig<RedirectActionConfigDto>(action.Config);

        return new ActionExecutionResult
        {
            Success = true,
            Result = config
        };
    }

    private ActionExecutionResult ExecuteTransformAction(ActionDto action, Dictionary<string, object> variables)
    {
        var config = DeserializeConfig<TransformActionConfigDto>(action.Config);

        if (string.IsNullOrEmpty(config.Input) || !variables.TryGetValue(config.Input, out var input))
        {
            return new ActionExecutionResult
            {
                Success = false,
                ErrorMessage = $"Input variable '{config.Input}' not found"
            };
        }

        return new ActionExecutionResult
        {
            Success = true,
            Result = config
        };
    }

    private ActionExecutionResult ExecuteAggregateAction(ActionDto action, Dictionary<string, object> variables)
    {
        var config = DeserializeConfig<AggregateActionConfigDto>(action.Config);

        var aggregatedData = new Dictionary<string, object>();

        foreach (var source in config.Sources ?? new List<string>())
        {
            if (variables.TryGetValue(source, out var value))
            {
                aggregatedData[source] = value;
            }
        }

        return new ActionExecutionResult
        {
            Success = true,
            Result = aggregatedData
        };
    }

    /// <summary>
    /// Helper to deserialize action config
    /// </summary>
    private T DeserializeConfig<T>(object config) where T : class, new()
    {
        if (config == null)
            return new T();

        if (config is T typed)
            return typed;

        // If config is already a string (JSON), deserialize directly
        if (config is string jsonString)
        {
            if (string.IsNullOrWhiteSpace(jsonString))
                return new T();

            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                return JsonSerializer.Deserialize<T>(jsonString, options) ?? new T();
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to deserialize config string: {ex.Message}. JSON: {jsonString}");
                return new T();
            }
        }

        if (config is JsonElement element)
        {
            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                return JsonSerializer.Deserialize<T>(element.GetRawText(), options) ?? new T();
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to deserialize JsonElement config: {ex.Message}");
                return new T();
            }
        }

        // Last resort: serialize to JSON string then deserialize
        try
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(config), options) ?? new T();
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to deserialize object config: {ex.Message}");
            return new T();
        }
    }
}
