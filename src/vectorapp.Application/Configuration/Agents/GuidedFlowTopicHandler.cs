using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using vectorapp.Chat;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Agents;

public interface IGuidedFlowTopicHandler : ITransientDependency
{
    /// <summary>
    /// Continues an in-progress GuidedFlow session, or starts one if a topic intent matches.
    /// Returns null when GuidedFlow does not apply (caller should fall through to Agent Logic / RAG).
    /// </summary>
    Task<WebChatAgentResponseDto> TryHandleAsync(
        Dataset dataset,
        string userPrompt,
        ChatSession chatSession,
        List<ImageInputDto> images = null);
}

/// <summary>
/// Executes node-based GuidedFlow definitions (message / input / switch / confirmation / action / end / validator).
/// </summary>
public class GuidedFlowTopicHandler : IGuidedFlowTopicHandler
{
    private const string GuidedFlowIntent = "GuidedFlow";
    private const string GuidedFlowStatus = "guided_flow";
    private const string MetaKey = "__guidedFlow";

    private readonly IRepository<AgentTopic, Guid> _topicRepository;
    private readonly IRepository<AgentTopicVersion, Guid> _versionRepository;

    public GuidedFlowTopicHandler(
        IRepository<AgentTopic, Guid> topicRepository,
        IRepository<AgentTopicVersion, Guid> versionRepository)
    {
        _topicRepository = topicRepository;
        _versionRepository = versionRepository;
    }

    public async Task<WebChatAgentResponseDto> TryHandleAsync(
        Dataset dataset,
        string userPrompt,
        ChatSession chatSession,
        List<ImageInputDto> images = null)
    {
        if (dataset == null || chatSession == null)
        {
            return null;
        }

        if (IsInGuidedFlow(chatSession))
        {
            return await ContinueFlowAsync(userPrompt, chatSession, images);
        }

        var match = await FindBestGuidedFlowTopicAsync(dataset.Id, userPrompt);
        if (match == null)
        {
            return null;
        }

        return await StartFlowAsync(match.Value.topic, match.Value.version, chatSession, userPrompt);
    }

    private static bool IsInGuidedFlow(ChatSession session)
    {
        return string.Equals(session.ChatIntentType, GuidedFlowIntent, StringComparison.OrdinalIgnoreCase)
               && string.Equals(session.AppointmentStatus, GuidedFlowStatus, StringComparison.OrdinalIgnoreCase)
               && !string.IsNullOrWhiteSpace(session.ActivePathId);
    }

    private async Task<(AgentTopic topic, AgentTopicVersion version)?> FindBestGuidedFlowTopicAsync(
        Guid datasetId,
        string userPrompt)
    {
        var topics = await _topicRepository.GetAll()
            .Where(t => t.DatasetId == datasetId
                        && t.IsEnabled
                        && t.AgentHandlerType == AgentHandlerTypeEnum.GuidedFlow)
            .OrderBy(t => t.Priority)
            .ThenBy(t => t.TopicName)
            .ToListAsync();

        if (topics.Count == 0)
        {
            return null;
        }

        AgentTopic bestTopic = null;
        var bestScore = 0;

        foreach (var topic in topics)
        {
            var score = ScoreIntentMatch(userPrompt, topic.TopicName, topic.IntentDescription);
            if (score > bestScore)
            {
                bestScore = score;
                bestTopic = topic;
            }
        }

        if (bestTopic == null || bestScore < 2)
        {
            return null;
        }

        var version = await ResolveFlowVersionAsync(bestTopic.Id);
        if (version == null || string.IsNullOrWhiteSpace(version.FlowDefinition))
        {
            return null;
        }

        var flow = NodeFlowDefinition.Parse(version.FlowDefinition);
        if (flow?.Nodes == null || flow.Nodes.Count == 0 || string.IsNullOrWhiteSpace(flow.EntryNodeId))
        {
            return null;
        }

        return (bestTopic, version);
    }

    private async Task<AgentTopicVersion> ResolveFlowVersionAsync(Guid topicId)
    {
        var versions = await _versionRepository.GetAll()
            .Where(v => v.AgentTopicId == topicId)
            .OrderByDescending(v => v.Version)
            .ToListAsync();

        return versions.FirstOrDefault(v => v.TopicVersionStatus == TopicVersionStatusEnum.Draft)
               ?? versions.FirstOrDefault(v => v.TopicVersionStatus == TopicVersionStatusEnum.Published);
    }

    private async Task<WebChatAgentResponseDto> StartFlowAsync(
        AgentTopic topic,
        AgentTopicVersion version,
        ChatSession chatSession,
        string userPrompt)
    {
        var flow = NodeFlowDefinition.Parse(version.FlowDefinition);
        if (flow?.Nodes == null || flow.Nodes.Count == 0)
        {
            return null;
        }

        chatSession.ChatIntentType = GuidedFlowIntent;
        chatSession.AppointmentStatus = GuidedFlowStatus;
        chatSession.ActivePathId = topic.Id.ToString();
        chatSession.ActivePathName = topic.TopicName;
        chatSession.CollectedFieldsJson = JsonSerializer.Serialize(new Dictionary<string, string>());
        WriteMeta(chatSession, topic.Id, version.Id, flow.EntryNodeId);
        chatSession.LastActivityAt = DateTime.UtcNow;

        var vars = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var result = AdvanceToInteractiveNode(flow, flow.EntryNodeId, vars, chatSession, topic, version, userPrompt);
        return result;
    }

    private async Task<WebChatAgentResponseDto> ContinueFlowAsync(
        string userPrompt,
        ChatSession chatSession,
        List<ImageInputDto> images)
    {
        if (!Guid.TryParse(chatSession.ActivePathId, out var topicId))
        {
            ClearGuidedFlow(chatSession);
            return null;
        }

        var topic = await _topicRepository.FirstOrDefaultAsync(topicId);
        if (topic == null || !topic.IsEnabled)
        {
            ClearGuidedFlow(chatSession);
            return null;
        }

        var version = await ResolveFlowVersionAsync(topic.Id);
        var flow = NodeFlowDefinition.Parse(version?.FlowDefinition);
        if (flow?.Nodes == null || flow.Nodes.Count == 0)
        {
            ClearGuidedFlow(chatSession);
            return null;
        }

        var meta = ReadMeta(chatSession);
        var currentNodeId = meta.TryGetValue(MetaKey + ".nodeId", out var nid) ? nid : flow.EntryNodeId;
        var vars = ReadSlots(chatSession);
        var current = flow.GetNode(currentNodeId);

        if (current == null)
        {
            ClearGuidedFlow(chatSession);
            return null;
        }

        // Apply user input to waiting node
        if (string.Equals(current.Type, "input", StringComparison.OrdinalIgnoreCase))
        {
            if (string.Equals(current.FieldType, "image", StringComparison.OrdinalIgnoreCase)
                || string.Equals(current.FieldType, "photo", StringComparison.OrdinalIgnoreCase))
            {
                if (images == null || images.Count == 0)
                {
                    return BuildWaitingResponse(
                        chatSession,
                        topic,
                        current,
                        userPrompt,
                        vars,
                        $"{ApplyPlaceholders(current.Prompt, vars, flow.Name)}\n\nPlease upload or paste a photo to continue.");
                }

                var fileName = images.Select(i => i?.FileName).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n))
                               ?? "photo.jpg";
                if (!string.IsNullOrWhiteSpace(current.VariableName))
                {
                    vars[current.VariableName] = $"[image:{fileName.Trim()}]";
                }
            }
            else
            {
                if (current.Required && string.IsNullOrWhiteSpace(userPrompt))
                {
                    return BuildWaitingResponse(
                        chatSession,
                        topic,
                        current,
                        userPrompt,
                        vars,
                        string.IsNullOrWhiteSpace(current.ErrorMessage)
                            ? current.Prompt
                            : current.ErrorMessage);
                }

                if (!string.IsNullOrWhiteSpace(current.VariableName))
                {
                    vars[current.VariableName] = userPrompt?.Trim() ?? string.Empty;
                }
            }

            chatSession.CollectedFieldsJson = JsonSerializer.Serialize(vars);
            var nextId = !string.IsNullOrWhiteSpace(current.SwitchNodeId)
                ? current.SwitchNodeId
                : current.NextNodeId;
            return AdvanceToInteractiveNode(flow, nextId, vars, chatSession, topic, version, userPrompt);
        }

        if (string.Equals(current.Type, "confirmation", StringComparison.OrdinalIgnoreCase))
        {
            var answer = userPrompt?.Trim() ?? string.Empty;
            var yesText = string.IsNullOrWhiteSpace(current.YesButtonText) ? "Yes" : current.YesButtonText;
            var isYes = string.Equals(answer, yesText, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(answer, "yes", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(answer, "y", StringComparison.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(current.ResultVariableName))
            {
                vars[current.ResultVariableName] = isYes ? "true" : "false";
            }

            chatSession.CollectedFieldsJson = JsonSerializer.Serialize(vars);
            var nextId = isYes ? current.YesNodeId : current.NoNodeId;
            return AdvanceToInteractiveNode(flow, nextId, vars, chatSession, topic, version, userPrompt);
        }

        if (string.Equals(current.Type, "validator", StringComparison.OrdinalIgnoreCase))
        {
            var validationResult = ValidateInput(current, userPrompt, vars);
            if (!string.IsNullOrWhiteSpace(current.ResultVariableName))
            {
                vars[current.ResultVariableName] = validationResult.IsValid ? "true" : "false";
            }

            if (!string.IsNullOrWhiteSpace(current.ErrorDetailVariableName))
            {
                vars[current.ErrorDetailVariableName] = validationResult.ErrorDetail ?? string.Empty;
            }

            if (validationResult.IsValid)
            {
                if (!string.IsNullOrWhiteSpace(current.NormalizeOnSuccess))
                {
                    var normalized = NormalizeInput(userPrompt, current.NormalizeOnSuccess);
                    if (!string.IsNullOrWhiteSpace(current.VariableName))
                    {
                        vars[current.VariableName] = normalized;
                    }
                }

                chatSession.CollectedFieldsJson = JsonSerializer.Serialize(vars);
                return AdvanceToInteractiveNode(flow, current.SuccessNodeId, vars, chatSession, topic, version, userPrompt);
            }

            // Validation failed - check retry count
            var retryKey = $"__validator_retries_{current.Id}";
            if (!vars.TryGetValue(retryKey, out var retryStr) || !int.TryParse(retryStr, out var retries))
            {
                retries = 0;
            }

            retries++;
            vars[retryKey] = retries.ToString();

            if (retries >= current.MaxRetries)
            {
                // Max retries exceeded - route to error
                chatSession.CollectedFieldsJson = JsonSerializer.Serialize(vars);
                var errorMsg = ApplyPlaceholders(
                    string.IsNullOrWhiteSpace(current.MaxRetriesExceededMessage)
                        ? "We've reached the retry limit. Let's move on."
                        : current.MaxRetriesExceededMessage,
                    vars,
                    flow.Name);

                if (!string.IsNullOrWhiteSpace(errorMsg))
                {
                    return BuildWaitingResponse(chatSession, topic, current, userPrompt, vars, errorMsg);
                }

                return AdvanceToInteractiveNode(flow, current.ErrorNodeId, vars, chatSession, topic, version, userPrompt);
            }

            // Show retry message
            chatSession.CollectedFieldsJson = JsonSerializer.Serialize(vars);
            var errorMessage = ApplyPlaceholders(
                validationResult.ErrorMessage ?? current.ErrorMessage ?? "That doesn't appear to be valid. Please try again.",
                vars,
                flow.Name);

            if (retries > 1 && !string.IsNullOrWhiteSpace(current.HelpMessage))
            {
                errorMessage += "\n\n" + ApplyPlaceholders(current.HelpMessage, vars, flow.Name);
            }

            return BuildWaitingResponse(chatSession, topic, current, userPrompt, vars, errorMessage);
        }

        // Unexpected waiting state — re-advance from current
        return AdvanceToInteractiveNode(flow, currentNodeId, vars, chatSession, topic, version, userPrompt);
    }

    private static WebChatAgentResponseDto AdvanceToInteractiveNode(
        NodeFlowDefinition flow,
        string startNodeId,
        Dictionary<string, string> vars,
        ChatSession chatSession,
        AgentTopic topic,
        AgentTopicVersion version,
        string userPrompt)
    {
        var messages = new List<string>();
        var nodeId = startNodeId;
        var guard = 0;

        while (!string.IsNullOrWhiteSpace(nodeId) && guard++ < 50)
        {
            var node = flow.GetNode(nodeId);
            if (node == null)
            {
                break;
            }

            WriteMeta(chatSession, topic.Id, version.Id, node.Id);
            chatSession.LastActivityAt = DateTime.UtcNow;

            if (string.Equals(node.Type, "message", StringComparison.OrdinalIgnoreCase))
            {
                var text = ApplyPlaceholders(node.Message, vars, flow.Name);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    messages.Add(text);
                }

                nodeId = node.NextNodeId;
                continue;
            }

            if (string.Equals(node.Type, "switch", StringComparison.OrdinalIgnoreCase))
            {
                nodeId = ResolveSwitch(node, vars);
                continue;
            }

            if (string.Equals(node.Type, "action", StringComparison.OrdinalIgnoreCase))
            {
                var text = ApplyPlaceholders(
                    !string.IsNullOrWhiteSpace(node.SuccessMessage) ? node.SuccessMessage : node.ExecutingMessage,
                    vars,
                    flow.Name);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    messages.Add(text);
                }

                // Phase 1: treat actions as successful no-ops
                nodeId = node.SuccessNodeId;
                continue;
            }

            if (string.Equals(node.Type, "end", StringComparison.OrdinalIgnoreCase))
            {
                var text = ApplyPlaceholders(node.Message, vars, flow.Name);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    messages.Add(text);
                }

                var completion = new WebChatAgentResponseDto
                {
                    Success = true,
                    UserPrompt = userPrompt,
                    ChatSessionId = chatSession.Id,
                    MessageText = string.Join("\n\n", messages.Where(m => !string.IsNullOrWhiteSpace(m))),
                    HasData = true,
                    SuggestedFollowUps = new List<string>(),
                    SourceReferences = new List<SourceReferenceDto>(),
                    Debug = BuildDebug(topic, "GuidedFlow.Complete", userPrompt, vars, node)
                };
                ClearGuidedFlow(chatSession);
                return completion;
            }

            if (string.Equals(node.Type, "input", StringComparison.OrdinalIgnoreCase)
                || string.Equals(node.Type, "confirmation", StringComparison.OrdinalIgnoreCase)
                || string.Equals(node.Type, "validator", StringComparison.OrdinalIgnoreCase))
            {
                var prompt = string.Equals(node.Type, "input", StringComparison.OrdinalIgnoreCase)
                    ? ApplyPlaceholders(node.Prompt, vars, flow.Name)
                    : ApplyPlaceholders(node.Message, vars, flow.Name);

                if (messages.Count > 0 && !string.IsNullOrWhiteSpace(prompt))
                {
                    messages.Add(prompt);
                    prompt = string.Join("\n\n", messages);
                }
                else if (messages.Count > 0)
                {
                    prompt = string.Join("\n\n", messages);
                }

                return BuildWaitingResponse(chatSession, topic, node, userPrompt, vars, prompt);
            }

            break;
        }

        // Fell off the graph
        var fallback = new WebChatAgentResponseDto
        {
            Success = true,
            UserPrompt = userPrompt,
            ChatSessionId = chatSession.Id,
            MessageText = messages.Count > 0
                ? string.Join("\n\n", messages)
                : "Thanks — I've finished this conversation.",
            HasData = true,
            SuggestedFollowUps = new List<string>(),
            SourceReferences = new List<SourceReferenceDto>(),
            Debug = BuildDebug(topic, "GuidedFlow.Complete", userPrompt, vars, null)
        };
        ClearGuidedFlow(chatSession);
        return fallback;
    }

    private static WebChatAgentResponseDto BuildWaitingResponse(
        ChatSession chatSession,
        AgentTopic topic,
        NodeFlowNode node,
        string userPrompt,
        Dictionary<string, string> vars,
        string messageText)
    {
        return new WebChatAgentResponseDto
        {
            Success = true,
            UserPrompt = userPrompt,
            ChatSessionId = chatSession.Id,
            MessageText = messageText,
            HasData = true,
            SuggestedFollowUps = BuildFollowUps(node),
            SourceReferences = new List<SourceReferenceDto>(),
            Debug = BuildDebug(topic, "GuidedFlow", userPrompt, vars, node)
        };
    }

    private static List<string> BuildFollowUps(NodeFlowNode node)
    {
        if (node == null)
        {
            return new List<string>();
        }

        if (string.Equals(node.Type, "confirmation", StringComparison.OrdinalIgnoreCase))
        {
            return new List<string>
            {
                string.IsNullOrWhiteSpace(node.YesButtonText) ? "Yes" : node.YesButtonText,
                string.IsNullOrWhiteSpace(node.NoButtonText) ? "No" : node.NoButtonText
            };
        }

        if (string.Equals(node.Type, "input", StringComparison.OrdinalIgnoreCase)
            && string.Equals(node.FieldType, "select", StringComparison.OrdinalIgnoreCase)
            && node.Options != null
            && node.Options.Count > 0)
        {
            return node.Options.Where(o => !string.IsNullOrWhiteSpace(o)).Select(o => o.Trim()).ToList();
        }

        return new List<string>();
    }

    private static string ResolveSwitch(NodeFlowNode node, Dictionary<string, string> vars)
    {
        vars.TryGetValue(node.VariableName ?? string.Empty, out var raw);
        raw ??= string.Empty;
        var caseSensitive = node.CaseSensitive;
        var value = caseSensitive ? raw : raw.ToLowerInvariant();
        var matchType = (node.MatchType ?? "exact").Trim().ToLowerInvariant();

        foreach (var route in node.Routes ?? new Dictionary<string, string>())
        {
            var key = route.Key ?? string.Empty;
            var routeKey = caseSensitive ? key : key.ToLowerInvariant();
            var matched = matchType switch
            {
                "contains" => value.Contains(routeKey),
                "startswith" => value.StartsWith(routeKey),
                "regex" => SafeRegex(raw, key, caseSensitive),
                _ => string.Equals(value, routeKey, StringComparison.Ordinal)
            };

            if (matched)
            {
                return route.Value;
            }
        }

        return node.DefaultNodeId;
    }

    private static bool SafeRegex(string input, string pattern, bool caseSensitive)
    {
        try
        {
            return Regex.IsMatch(
                input ?? string.Empty,
                pattern ?? string.Empty,
                caseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static string ApplyPlaceholders(
        string template,
        Dictionary<string, string> vars,
        string flowName)
    {
        if (string.IsNullOrEmpty(template))
        {
            return string.Empty;
        }

        return Regex.Replace(
            template,
            @"\{([a-zA-Z0-9_]+)\}",
            match =>
            {
                var key = match.Groups[1].Value;
                if (string.Equals(key, "flowName", StringComparison.OrdinalIgnoreCase))
                {
                    return flowName ?? string.Empty;
                }

                if (vars != null && vars.TryGetValue(key, out var value))
                {
                    return value ?? string.Empty;
                }

                return string.Empty;
            });
    }

    private static DebugMetadataDto BuildDebug(
        AgentTopic topic,
        string executedPath,
        string userPrompt,
        Dictionary<string, string> vars,
        NodeFlowNode node)
    {
        return new DebugMetadataDto
        {
            IsDebugMode = true,
            Timestamp = DateTime.UtcNow,
            DetectedIntent = topic?.IntentDescription,
            ExecutedPath = executedPath,
            ActivePathId = topic?.Id.ToString(),
            ActivePathName = topic?.TopicName,
            ProcessedInput = userPrompt,
            SessionState = GuidedFlowStatus,
            CurrentFieldName = node?.VariableName ?? node?.Id,
            CollectedFields = vars ?? new Dictionary<string, string>(),
            LogicSummary = node == null
                ? $"GuidedFlow topic '{topic?.TopicName}' completed."
                : $"GuidedFlow node '{node.Id}' ({node.Type}).",
            PathsEvaluated = new List<string> { topic?.TopicName ?? "GuidedFlow" },
            ExecutionFlow = new List<string>
            {
                "Match AgentTopic intent",
                "Load node-based flowDefinition",
                node == null ? "Complete flow" : $"At node: {node.Id} ({node.Type})"
            }
        };
    }

    private static void ClearGuidedFlow(ChatSession chatSession)
    {
        chatSession.ChatIntentType = "RAG";
        chatSession.AppointmentStatus = string.Empty;
        chatSession.ActivePathId = string.Empty;
        chatSession.ActivePathName = string.Empty;
        chatSession.CurrentFieldIndex = null;
        chatSession.LastActivityAt = DateTime.UtcNow;
    }

    private static void WriteMeta(ChatSession chatSession, Guid topicId, Guid versionId, string nodeId)
    {
        chatSession.AppointmentNotes = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            [MetaKey + ".topicId"] = topicId.ToString(),
            [MetaKey + ".versionId"] = versionId.ToString(),
            [MetaKey + ".nodeId"] = nodeId ?? string.Empty
        });
    }

    private static Dictionary<string, string> ReadSlots(ChatSession chatSession)
    {
        if (string.IsNullOrWhiteSpace(chatSession?.CollectedFieldsJson))
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(chatSession.CollectedFieldsJson)
                   ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private static Dictionary<string, string> ReadMeta(ChatSession chatSession)
    {
        if (string.IsNullOrWhiteSpace(chatSession?.AppointmentNotes))
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(chatSession.AppointmentNotes)
                   ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    internal static int ScoreIntentMatch(string userPrompt, string topicName, string intentDescription)
    {
        var promptTokens = Tokenize(userPrompt);
        var intentTokens = Tokenize($"{topicName} {intentDescription}");
        if (intentTokens.Count == 0)
        {
            return 0;
        }

        var score = 0;
        foreach (var intentToken in intentTokens)
        {
            if (promptTokens.Contains(intentToken))
            {
                score += 2;
                continue;
            }

            if (promptTokens.Any(p =>
                    p.StartsWith(intentToken, StringComparison.OrdinalIgnoreCase)
                    || intentToken.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            {
                score += 1;
            }
        }

        return score;
    }

    private static HashSet<string> Tokenize(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        var parts = text
            .ToLowerInvariant()
            .Split(new[] { ' ', '\t', '\r', '\n', ',', '.', '?', '!', ';', ':', '/', '\\', '-', '_', '"', '\'' },
                StringSplitOptions.RemoveEmptyEntries);

        var stop = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "a", "an", "the", "and", "or", "to", "of", "in", "on", "for", "is", "are", "do", "you", "we",
            "what", "which", "who", "how", "can", "i", "me", "my", "your", "with", "about"
        };

        return parts
            .Where(p => p.Length > 2 && !stop.Contains(p))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static ValidationResult ValidateInput(NodeFlowNode validatorNode, string userInput, Dictionary<string, string> vars)
    {
        if (string.IsNullOrWhiteSpace(userInput))
        {
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Input is required.",
                ErrorDetail = "empty_input"
            };
        }

        var strategy = (validatorNode.ValidationStrategy ?? "allowedValues").ToLowerInvariant().Trim();
        return strategy switch
        {
            "allowedvalues" => ValidateAllowedValues(validatorNode, userInput),
            "regex" => ValidateRegex(validatorNode, userInput),
            "function" => ValidateFunction(validatorNode, userInput),
            "rag" => ValidateRag(validatorNode, userInput),
            "custom" => ValidateCustom(validatorNode, userInput),
            _ => new ValidationResult { IsValid = true }
        };
    }

    private static ValidationResult ValidateAllowedValues(NodeFlowNode validatorNode, string userInput)
    {
        if (string.IsNullOrWhiteSpace(validatorNode.StrategyConfig))
        {
            return new ValidationResult { IsValid = true };
        }

        try
        {
            using var doc = JsonDocument.Parse(validatorNode.StrategyConfig);
            var root = doc.RootElement;

            if (!root.TryGetProperty("values", out var valuesEl) || valuesEl.ValueKind != JsonValueKind.Array)
            {
                return new ValidationResult { IsValid = true };
            }

            var caseSensitive = !root.TryGetProperty("caseSensitive", out var cs) || cs.ValueKind != JsonValueKind.False;
            var allowPartialMatch = root.TryGetProperty("allowPartialMatch", out var apm) && apm.ValueKind == JsonValueKind.True;

            var input = caseSensitive ? userInput : userInput.ToLowerInvariant();
            var values = valuesEl.EnumerateArray()
                .Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => caseSensitive ? s : s.ToLowerInvariant())
                .ToList();

            foreach (var value in values)
            {
                if (allowPartialMatch)
                {
                    if (input.Contains(value) || value.Contains(input))
                    {
                        return new ValidationResult { IsValid = true };
                    }
                }
                else
                {
                    if (string.Equals(input, value, StringComparison.Ordinal))
                    {
                        return new ValidationResult { IsValid = true };
                    }
                }
            }

            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = $"'{userInput}' is not in the list of valid values.",
                ErrorDetail = "invalid_value"
            };
        }
        catch
        {
            return new ValidationResult { IsValid = true };
        }
    }

    private static ValidationResult ValidateRegex(NodeFlowNode validatorNode, string userInput)
    {
        if (string.IsNullOrWhiteSpace(validatorNode.StrategyConfig))
        {
            return new ValidationResult { IsValid = true };
        }

        try
        {
            using var doc = JsonDocument.Parse(validatorNode.StrategyConfig);
            var root = doc.RootElement;

            if (!root.TryGetProperty("pattern", out var patternEl) || patternEl.ValueKind != JsonValueKind.String)
            {
                return new ValidationResult { IsValid = true };
            }

            var pattern = patternEl.GetString();
            var caseSensitive = !root.TryGetProperty("caseSensitive", out var cs) || cs.ValueKind != JsonValueKind.False;

            if (SafeRegex(userInput, pattern, caseSensitive))
            {
                return new ValidationResult { IsValid = true };
            }

            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = $"'{userInput}' does not match the required format.",
                ErrorDetail = "format_mismatch"
            };
        }
        catch
        {
            return new ValidationResult { IsValid = true };
        }
    }

    private static ValidationResult ValidateFunction(NodeFlowNode validatorNode, string userInput)
    {
        // Phase 1: Functions are not yet implemented. Always pass through.
        // In Phase 2, this would call an external endpoint to validate the input.
        return new ValidationResult { IsValid = true };
    }

    private static ValidationResult ValidateRag(NodeFlowNode validatorNode, string userInput)
    {
        // Phase 1: RAG validation is not yet implemented. Always pass through.
        // In Phase 2, this would use LLM/RAG to interpret and validate the input.
        return new ValidationResult { IsValid = true };
    }

    private static ValidationResult ValidateCustom(NodeFlowNode validatorNode, string userInput)
    {
        // Phase 1: Custom validation is not yet implemented. Always pass through.
        // In Phase 2, this would evaluate custom expressions or call custom logic.
        return new ValidationResult { IsValid = true };
    }

    private static string NormalizeInput(string userInput, string normalizationConfig)
    {
        if (string.IsNullOrWhiteSpace(normalizationConfig) || string.IsNullOrWhiteSpace(userInput))
        {
            return userInput;
        }

        try
        {
            using var doc = JsonDocument.Parse(normalizationConfig);
            var root = doc.RootElement;

            if (!root.TryGetProperty("transform", out var transformEl) || transformEl.ValueKind != JsonValueKind.String)
            {
                return userInput;
            }

            var transform = transformEl.GetString()?.ToLowerInvariant() ?? string.Empty;
            return transform switch
            {
                "uppercase" => userInput.ToUpperInvariant(),
                "lowercase" => userInput.ToLowerInvariant(),
                "trim" => userInput.Trim(),
                "format" => FormatInput(userInput, root),
                _ => userInput
            };
        }
        catch
        {
            return userInput;
        }
    }

    private static string FormatInput(string userInput, JsonElement root)
    {
        if (!root.TryGetProperty("formatPattern", out var patternEl) || patternEl.ValueKind != JsonValueKind.String)
        {
            return userInput;
        }

        var pattern = patternEl.GetString();
        // Simple format example: "(###) ###-####" for phone numbers
        // This is a basic implementation; enhance as needed
        if (pattern == "(###) ###-####")
        {
            var digits = Regex.Replace(userInput, @"\D", string.Empty);
            if (digits.Length >= 10)
            {
                return $"({digits.Substring(0, 3)}) {digits.Substring(3, 3)}-{digits.Substring(6, 4)}";
            }
        }

        return userInput;
    }
}

internal class ValidationResult
{
    public bool IsValid { get; set; }
    public string ErrorMessage { get; set; }
    public string ErrorDetail { get; set; }
}

internal class NodeFlowDefinition
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string EntryNodeId { get; set; }
    public Dictionary<string, NodeFlowNode> Nodes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public NodeFlowNode GetNode(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || Nodes == null)
        {
            return null;
        }

        return Nodes.TryGetValue(id, out var node) ? node : null;
    }

    public static NodeFlowDefinition Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!root.TryGetProperty("nodes", out var nodesEl) || nodesEl.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var nodes = new Dictionary<string, NodeFlowNode>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in nodesEl.EnumerateObject())
            {
                var node = NodeFlowNode.FromJson(prop.Name, prop.Value);
                if (node != null)
                {
                    nodes[node.Id] = node;
                }
            }

            if (nodes.Count == 0)
            {
                return null;
            }

            var entry = GetString(root, "entryNodeId");
            if (string.IsNullOrWhiteSpace(entry) || !nodes.ContainsKey(entry))
            {
                entry = nodes.Keys.First();
            }

            return new NodeFlowDefinition
            {
                Id = GetString(root, "id"),
                Name = GetString(root, "name"),
                EntryNodeId = entry,
                Nodes = nodes
            };
        }
        catch
        {
            return null;
        }
    }

    private static string GetString(JsonElement el, string name)
    {
        if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(name, out var prop))
        {
            return null;
        }

        return prop.ValueKind == JsonValueKind.String ? prop.GetString() : prop.ToString();
    }
}

internal class NodeFlowNode
{
    public string Id { get; set; }
    public string Type { get; set; }
    public string Name { get; set; }
    public string Message { get; set; }
    public string Prompt { get; set; }
    public string FieldType { get; set; }
    public string VariableName { get; set; }
    public bool Required { get; set; } = true;
    public List<string> Options { get; set; } = new();
    public string ErrorMessage { get; set; }
    public string NextNodeId { get; set; }
    public string SwitchNodeId { get; set; }
    public Dictionary<string, string> Routes { get; set; } = new();
    public string DefaultNodeId { get; set; }
    public bool CaseSensitive { get; set; }
    public string MatchType { get; set; } = "exact";
    public string YesNodeId { get; set; }
    public string NoNodeId { get; set; }
    public string ResultVariableName { get; set; }
    public string YesButtonText { get; set; } = "Yes";
    public string NoButtonText { get; set; } = "No";
    public string ActionType { get; set; }
    public string SuccessNodeId { get; set; }
    public string ErrorNodeId { get; set; }
    public string ExecutingMessage { get; set; }
    public string SuccessMessage { get; set; }
    public string ExitStatus { get; set; }
    public string ValidationStrategy { get; set; }
    public string StrategyConfig { get; set; }
    public int MaxRetries { get; set; }
    public string MaxRetriesExceededMessage { get; set; }
    public string ErrorDetailVariableName { get; set; }
    public string NormalizeOnSuccess { get; set; }
    public bool AllowPartialMatch { get; set; }
    public string HelpMessage { get; set; }

    public static NodeFlowNode FromJson(string key, JsonElement el)
    {
        if (el.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var type = GetString(el, "type");
        if (string.IsNullOrWhiteSpace(type))
        {
            return null;
        }

        var node = new NodeFlowNode
        {
            Id = GetString(el, "id") ?? key,
            Type = type.Trim().ToLowerInvariant(),
            Name = GetString(el, "name"),
            Message = GetString(el, "message"),
            Prompt = GetString(el, "prompt"),
            FieldType = GetString(el, "fieldType") ?? "text",
            VariableName = GetString(el, "variableName"),
            Required = !el.TryGetProperty("required", out var req) || req.ValueKind != JsonValueKind.False,
            ErrorMessage = GetString(el, "errorMessage"),
            NextNodeId = GetString(el, "nextNodeId"),
            SwitchNodeId = GetString(el, "switchNodeId"),
            DefaultNodeId = GetString(el, "defaultNodeId"),
            CaseSensitive = el.TryGetProperty("caseSensitive", out var cs) && cs.ValueKind == JsonValueKind.True,
            MatchType = GetString(el, "matchType") ?? "exact",
            YesNodeId = GetString(el, "yesNodeId"),
            NoNodeId = GetString(el, "noNodeId"),
            ResultVariableName = GetString(el, "resultVariableName"),
            YesButtonText = GetString(el, "yesButtonText") ?? "Yes",
            NoButtonText = GetString(el, "noButtonText") ?? "No",
            ActionType = GetString(el, "actionType"),
            SuccessNodeId = GetString(el, "successNodeId"),
            ErrorNodeId = GetString(el, "errorNodeId"),
            ExecutingMessage = GetString(el, "executingMessage"),
            SuccessMessage = GetString(el, "successMessage"),
            ExitStatus = GetString(el, "exitStatus") ?? "success",
            ValidationStrategy = GetString(el, "validationStrategy") ?? "allowedValues",
            StrategyConfig = GetString(el, "strategyConfig"),
            MaxRetries = el.TryGetProperty("maxRetries", out var mr) && int.TryParse(mr.ToString(), out var retries) ? retries : 3,
            MaxRetriesExceededMessage = GetString(el, "maxRetriesExceededMessage"),
            ErrorDetailVariableName = GetString(el, "errorDetailVariableName"),
            NormalizeOnSuccess = GetString(el, "normalizeOnSuccess"),
            AllowPartialMatch = el.TryGetProperty("allowPartialMatch", out var apm) && apm.ValueKind == JsonValueKind.True,
            HelpMessage = GetString(el, "helpMessage"),
            Options = ReadStringArray(el, "options"),
            Routes = ReadStringMap(el, "routes")
        };

        return node;
    }

    private static string GetString(JsonElement el, string name)
    {
        if (!el.TryGetProperty(name, out var prop))
        {
            return null;
        }

        return prop.ValueKind == JsonValueKind.String ? prop.GetString() : prop.ToString();
    }

    private static List<string> ReadStringArray(JsonElement el, string name)
    {
        if (!el.TryGetProperty(name, out var prop) || prop.ValueKind != JsonValueKind.Array)
        {
            return new List<string>();
        }

        return prop.EnumerateArray()
            .Select(x => x.ValueKind == JsonValueKind.String ? x.GetString() : x.ToString())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList();
    }

    private static Dictionary<string, string> ReadStringMap(JsonElement el, string name)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!el.TryGetProperty(name, out var prop) || prop.ValueKind != JsonValueKind.Object)
        {
            return map;
        }

        foreach (var p in prop.EnumerateObject())
        {
            map[p.Name] = p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.ToString();
        }

        return map;
    }
}
