using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.UI;
using Microsoft.Extensions.Configuration;
using vectorapp.Application.Configuration.Utilities;
using vectorapp.Chat;
using vectorapp.Chat.Dtos;
using vectorapp.Configuration.Agents;
using vectorapp.Configuration.Dtos;
using vectorapp.Scheduling;
using vectorapp.Scheduling.Dtos;
using vectorapp.Storage;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Enhanced WebChat Agent Executor that uses declarative logic engine.
/// Routes requests based on JSON configuration instead of hard-coded C# logic.
/// </summary>
public class WebChatAgentExecutorV2 : vectorappAppServiceBase, IAgentExecutor, ITransientDependency
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IKnowledgeChunksAppService _knowledgeChunksAppService;
    private readonly IConfigurationRoot _appConfiguration;
    private readonly IAppointmentLocationService _appointmentLocationService;
    private readonly IWebChatLogicEngine _logicEngine;
    private readonly IWebChatDebugService _debugService;
    private readonly IGuidedFlowTopicHandler _guidedFlowTopicHandler;

    public WebChatAgentExecutorV2(
        IRepository<Dataset, Guid> datasetRepository,
        IKnowledgeChunksAppService knowledgeChunksAppService,
        IAppConfigurationAccessor appConfigurationAccessor,
        IAppointmentLocationService appointmentLocationService,
        IWebChatLogicEngine logicEngine,
        IWebChatDebugService debugService,
        IGuidedFlowTopicHandler guidedFlowTopicHandler)
    {
        _datasetRepository = datasetRepository;
        _knowledgeChunksAppService = knowledgeChunksAppService;
        _appConfiguration = appConfigurationAccessor.Configuration;
        _appointmentLocationService = appointmentLocationService;
        _logicEngine = logicEngine;
        _debugService = debugService;
        _guidedFlowTopicHandler = guidedFlowTopicHandler;
    }

    public bool CanExecute(string agentType)
    {
        return agentType == AgentTypeConsts.WebChat;
    }

    /// <summary>
    /// Public API method matching IAgentExecutor interface.
    /// Executes the agent with optional session context and images.
    /// If chatSessionId is provided, loads the existing ChatSession to maintain conversation state.
    /// If no chatSessionId is provided, creates a new ChatSession for the conversation.
    /// Images are passed through for vision-capable implementations.
    /// The ChatSession is always available for use throughout execution and returned in responses.
    /// </summary>
    public async Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt, Guid? chatSessionId = null, List<ImageInputDto> images = null)
    {
        ChatSession chatSession = null;
        var chatSessionRepository = IocManager.Instance.Resolve<IRepository<ChatSession, Guid>>();

        // Try to load existing ChatSession if ID is provided
        if (chatSessionId.HasValue && chatSessionId.Value != Guid.Empty)
        {
            try
            {
                chatSession = await chatSessionRepository.FirstOrDefaultAsync(chatSessionId.Value);
                Logger.Info($"Loaded existing ChatSession {chatSessionId}");
            }
            catch (Exception ex)
            {
                Logger.Warn($"Failed to load ChatSession {chatSessionId}: {ex.Message}");
            }
        }

        // Create a new ChatSession if none exists (first turn of conversation)
        if (chatSession == null)
        {
            try
            {
                chatSession = new ChatSession
                {
                    DatasetId = dataset.Id,
                    TenantId = AbpSession.TenantId,
                    ChatIntentType = "RAG",  // Default to RAG (Retrieval-Augmented Generation) for WebChat
                    Name = string.Empty,
                    Email = string.Empty,
                    Phone = string.Empty,
                    PostalCode = string.Empty,
                    County = string.Empty,
                    State = string.Empty,
                    AppointmentStatus = string.Empty,
                    CreationTime = DateTime.UtcNow,
                    LastActivityAt = DateTime.UtcNow
                };

                await chatSessionRepository.InsertAsync(chatSession);
                await CurrentUnitOfWork.SaveChangesAsync();

                Logger.Info($"Created new ChatSession {chatSession.Id} for WebChat agent execution");
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to create new ChatSession: {ex.Message}", ex);
                throw new UserFriendlyException("Failed to initialize chat session. Please try again.");
            }
        }

        // Log if images were provided
        if (images?.Count > 0)
        {
            Logger.Info($"ExecuteAsync: Received {images.Count} image(s) for vision-enabled chat");
        }

        // Execute with the ChatSession (either loaded or newly created) and images
        return await ExecuteInternalAsync(dataset, userPrompt, chatSession, null, images);
    }

    /// <summary>
    /// Internal method that handles all execution scenarios.
    /// Used by the public ExecuteAsync and by the application layer for advanced features.
    /// Images are passed through for vision-capable implementations.
    /// </summary>
    internal async Task<AgentResponseDto> ExecuteInternalAsync(
        Dataset dataset,
        string userPrompt,
        ChatSession chatSession = null,
        PromptAttributesDto promptAttributes = null,
        List<ImageInputDto> images = null)
    {
        try
        {
            Logger.Info($"Starting WebChat agent execution (V2) for dataset '{dataset.Name}' with prompt: {userPrompt}");

            // 1) Agent Topics GuidedFlow (intent match or continue in-session flow)
            var guided = await _guidedFlowTopicHandler.TryHandleAsync(dataset, userPrompt, chatSession, images);
            if (guided != null)
            {
                Logger.Info("Handled by Agent Topics GuidedFlow");
                if (chatSession != null)
                {
                    try
                    {
                        var chatSessionRepository = IocManager.Instance.Resolve<IRepository<ChatSession, Guid>>();
                        await chatSessionRepository.UpdateAsync(chatSession);
                        await CurrentUnitOfWork.SaveChangesAsync();
                    }
                    catch (Exception ex)
                    {
                        Logger.Warn($"Failed to persist GuidedFlow ChatSession state: {ex.Message}");
                    }
                }

                return guided;
            }

            // 2) Declarative Agent Logic if configured
            var agentLogic = ParseAgentLogic(dataset.AgentLogic);

            if (agentLogic != null)
            {
                Logger.Info("Using declarative logic configuration");
                return await ExecuteWithLogicAsync(dataset, userPrompt, agentLogic, chatSession, promptAttributes, images);
            }

            // 3) Fallback RAG
            Logger.Info("No agent logic configured, using fallback hard-coded logic");
            return await ExecuteFallbackAsync(dataset, userPrompt, chatSession, promptAttributes, images);
        }
        catch (UserFriendlyException uex)
        {
            Logger.Warn($"User-friendly error in WebChat execution: {uex.Message}");
            return new WebChatAgentResponseDto
            {
                Success = false,
                ErrorMessage = uex.Message,
                UserPrompt = userPrompt
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"WebChat Agent failed: {ex.Message}", ex);
            return new WebChatAgentResponseDto
            {
                Success = false,
                ErrorMessage = $"Chat execution failed: {ex.Message}",
                UserPrompt = userPrompt
            };
        }
    }

    /// <summary>
    /// Executes the agent using declarative logic configuration
    /// </summary>
    private async Task<AgentResponseDto> ExecuteWithLogicAsync(
        Dataset dataset,
        string userPrompt,
        WebChatAgentLogicDto logic,
        ChatSession chatSession = null,
        PromptAttributesDto promptAttributes = null,
        List<ImageInputDto> images = null)
    {
        // Log if images were provided
        if (images?.Count > 0)
        {
            Logger.Info($"ExecuteWithLogicAsync: Received {images.Count} image(s) for vision-enabled chat");
        }

        // Create debug context
        var debugContext = _debugService.CreateDebugContext(userPrompt);

        var context = new Dictionary<string, object>
        {
            ["datasetId"] = dataset.Id,
            ["datasetName"] = dataset.Name,
            ["timestamp"] = DateTime.UtcNow
        };

        // Add ChatSession context if provided
        if (chatSession != null)
        {
            var sessionContext = BuildSessionContext(chatSession);
            foreach (var kvp in sessionContext)
            {
                context[kvp.Key] = kvp.Value;
            }
        }

        // Add prompt attributes if provided
        if (promptAttributes != null)
        {
            var attributeContext = PromptAttributesHelper.ToContextDictionary(promptAttributes);
            foreach (var kvp in attributeContext)
            {
                context[kvp.Key] = kvp.Value;
            }
        }

        // CRITICAL: If we're in the middle of field collection, stay in that path
        // Don't re-evaluate all paths, just continue with the field collection logic
        DecisionPathExecutionResult logicResult = null;

        if (chatSession != null && chatSession.AppointmentStatus == "field_collecting" && !string.IsNullOrEmpty(chatSession.ActivePathId))
        {
            Logger.Info($"Session is in field_collecting mode - continuing active path: {chatSession.ActivePathName}");

            // Find the active field collection path and execute it directly
            var fieldCollectionPath = logic.Paths?.FirstOrDefault(p => p.Id.ToString() == chatSession.ActivePathId);
            if (fieldCollectionPath != null)
            {
                Logger.Info($"Continuing with active field collection path: {fieldCollectionPath.Name}");
                // Create a logic result that continues the field collection without re-evaluating conditions
                logicResult = new DecisionPathExecutionResult
                {
                    Success = true,
                    ExecutedPath = fieldCollectionPath,
                    ActionResults = fieldCollectionPath.Actions?.Select(a => new ActionExecutionResult
                    {
                        Action = a,
                        Success = true
                    }).ToList() ?? new List<ActionExecutionResult>(),
                    Variables = context,
                    ErrorMessage = null
                };

                Logger.Info("Bypassed path evaluation - using active field collection path directly");
            }
        }

        // If not in field collection mode, evaluate logic normally
        if (logicResult == null)
        {
            logicResult = await _logicEngine.EvaluateLogicAsync(logic, userPrompt, context, debugContext);
        }

        if (!logicResult.Success)
        {
            return new WebChatAgentResponseDto
            {
                Success = false,
                ErrorMessage = logicResult.ErrorMessage ?? "No matching logic paths found",
                UserPrompt = userPrompt,
                ChatSessionId = chatSession?.Id ?? Guid.Empty,
                Debug = _debugService.FinalizeDebugContext(debugContext, "routing_failed", new(), null, context)
            };
        }

        Logger.Info($"Logic path executed: {logicResult.ExecutedPath?.Name}");

        // Record path execution in debug
        _debugService.RecordPathExecution(debugContext, logicResult.ExecutedPath?.Name, logicResult.ExecutedPath?.Id);

        // Store the active path in ChatSession for context tracking
        // This ensures that subsequent turns continue following the path's logic
        if (chatSession != null && logicResult.ExecutedPath != null)
        {
            // Check if this path performs field collection
            bool isFieldCollectionPath = (logicResult.ActionResults != null &&
                logicResult.ActionResults.Any(ar => ar.Action?.Type?.ToLower() == "fieldcollection"));

            if (isFieldCollectionPath)
            {
                // For field collection paths, retain the path context so we can continue collecting
                chatSession.ActivePathId = logicResult.ExecutedPath.Id;
                chatSession.ActivePathName = logicResult.ExecutedPath.Name;
                chatSession.AppointmentStatus = "field_collecting";
                Logger.Info($"Stored field collection path context: Id='{chatSession.ActivePathId}', Name='{chatSession.ActivePathName}'");
            }
            else
            {
                // For other paths, just track the active path
                chatSession.ActivePathId = logicResult.ExecutedPath.Id;
                chatSession.ActivePathName = logicResult.ExecutedPath.Name;
                Logger.Info($"Stored active path context: Id='{chatSession.ActivePathId}', Name='{chatSession.ActivePathName}'");
            }
        }

        // Process the executed path's actions
        var response = new WebChatAgentResponseDto
        {
            Success = true,
            UserPrompt = userPrompt,
            ChatSessionId = chatSession?.Id ?? Guid.Empty,
            MessageText = string.Empty,
            SourceReferences = new List<SourceReferenceDto>(),
            SuggestedFollowUps = new List<string>()
        };

        // Load collected fields for debug
        Dictionary<string, string> collectedFields = new();
        if (chatSession != null && !string.IsNullOrEmpty(chatSession.AppointmentNotes))
        {
            try
            {
                collectedFields = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(
                    chatSession.AppointmentNotes) ?? new();
            }
            catch { }
        }

        // Execute each action
        foreach (var action in logicResult.ActionResults)
        {
            try
            {
                _debugService.RecordActionExecution(debugContext, action.Action.Type);

                var actionResult = await ExecuteActionAsync(action.Action, logicResult.Variables, dataset);

                // Accumulate results
                if (action.Action.Type?.ToLower() == "rag")
                {
                    response.MessageText += await ProcessRagActionAsync(actionResult, dataset.Id);
                }
                else if (action.Action.Type?.ToLower() == "appointment")
                {
                    response.MessageText += await ProcessAppointmentActionAsync(actionResult);
                }
                else if (action.Action.Type?.ToLower() == "fieldcollection")
                {
                    response.MessageText += await ProcessFieldCollectionAsync(actionResult, chatSession, userPrompt);
                }
                else if (action.Action.Type?.ToLower() == "redirect")
                {
                    response.MessageText += ProcessRedirectAction(actionResult);
                }
                else if (action.Action.Type?.ToLower() == "image_classify")
                {
                    // Process image classification and continue with nested paths
                    var classificationResponse = await ProcessImageClassifyActionAsync(
                        action.Action,
                        logicResult.Variables,
                        dataset,
                        images,
                        logic,
                        chatSession,
                        debugContext);

                    if (classificationResponse != null)
                    {
                        return classificationResponse;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"Error executing action: {ex.Message}", ex);
                _debugService.RecordWarning(debugContext, $"Action error: {ex.Message}");

                if (action.Action.StopOnError)
                {
                    throw;
                }
            }
        }

        // Reload collected fields after execution
        if (chatSession != null && !string.IsNullOrEmpty(chatSession.AppointmentNotes))
        {
            try
            {
                collectedFields = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(
                    chatSession.AppointmentNotes) ?? new();
            }
            catch { }
        }

        // Determine current field name being asked
        string currentFieldName = null;
        try
        {
            var fieldCollectionService = IocManager.Instance.Resolve<IFieldCollectionService>();
            // This would require parsing from response, for now we'll leave as null
        }
        catch { }

        // Add debug metadata
        response.Debug = _debugService.FinalizeDebugContext(
            debugContext,
            "executing",
            collectedFields,
            currentFieldName,
            context
        );

        // Save ChatSession changes if it was modified
        if (chatSession != null)
        {
            try
            {
                var chatSessionRepository = IocManager.Instance.Resolve<IRepository<ChatSession, Guid>>();
                await chatSessionRepository.UpdateAsync(chatSession);
                Logger.Info("ChatSession saved with updated state and collected fields");
            }
            catch (Exception ex)
            {
                Logger.Warn($"Failed to save ChatSession: {ex.Message}");
                _debugService.RecordWarning(debugContext, $"ChatSession save failed: {ex.Message}");
            }
        }

        // Add suggested follow-ups
        response.SuggestedFollowUps = new List<string>
        {
            "Tell me more",
            "Next steps?",
            "What else?"
        };

        return response;
    }

    /// <summary>
    /// Builds session context dictionary from ChatSession
    /// Includes detection of active field collection path based on stored state and path context
    /// </summary>
    private Dictionary<string, object> BuildSessionContext(ChatSession session)
    {
        var context = new Dictionary<string, object>();

        if (session == null)
            return context;

        context["sessionId"] = session.Id;
        context["sessionStartTime"] = session.CreationTime;
        context["sessionEndTime"] = session.EndedAt;
        context["sessionDurationMinutes"] = session.EndedAt != default(DateTime)
            ? (int)(session.EndedAt - session.CreationTime).TotalMinutes
            : (int)(DateTime.UtcNow - session.CreationTime).TotalMinutes;
        context["customerName"] = session.Name;
        context["customerEmail"] = session.Email;
        context["customerPhone"] = session.Phone;
        context["postalCode"] = session.PostalCode;
        context["county"] = session.County;
        context["appointmentStatus"] = session.AppointmentStatus;
        context["lastActivityTime"] = session.LastActivityAt;
        context["isReturningCustomer"] = session.EndedAt != default(DateTime) && session.EndedAt < DateTime.UtcNow;

        // Store active path context for path-aware routing
        context["activePath"] = session.ActivePathId ?? session.AppointmentStatus;
        context["activePathName"] = session.ActivePathName;
        context["currentFieldIndex"] = session.CurrentFieldIndex ?? 0;

        // Store collected fields from previous turns
        if (!string.IsNullOrEmpty(session.CollectedFieldsJson))
        {
            try
            {
                var collectedData = JsonSerializer.Deserialize<Dictionary<string, string>>(session.CollectedFieldsJson);
                if (collectedData != null)
                {
                    context["collectedFields"] = collectedData;
                    Logger.Info($"Session context: Loaded {collectedData.Count} previously collected fields");
                }
            }
            catch (Exception ex)
            {
                Logger.Warn($"Session context: Failed to deserialize CollectedFieldsJson - {ex.Message}");
            }
        }

        // Also check legacy AppointmentNotes for backward compatibility
        if (string.IsNullOrEmpty(session.CollectedFieldsJson) && !string.IsNullOrEmpty(session.AppointmentNotes))
        {
            try
            {
                var collectedData = JsonSerializer.Deserialize<Dictionary<string, string>>(session.AppointmentNotes);
                if (collectedData != null)
                {
                    context["collectedFields"] = collectedData;
                    Logger.Info($"Session context: Loaded {collectedData.Count} fields from legacy AppointmentNotes");
                }
            }
            catch (Exception ex)
            {
                Logger.Warn($"Session context: Failed to deserialize AppointmentNotes - {ex.Message}");
            }
        }

        Logger.Info($"Session context built: Name={session.Name}, ActivePath={session.ActivePathId}, Status={session.AppointmentStatus}");

        return context;
    }

    /// <summary>
    /// Executes a single action from the logic configuration
    /// </summary>
    private async Task<ActionExecutionResult> ExecuteActionAsync(
        ActionDto action,
        Dictionary<string, object> variables,
        Dataset dataset)
    {
        return await _logicEngine.ExecuteActionAsync(action, variables, dataset);
    }

    /// <summary>
    /// Processes a RAG action by searching knowledge and building context
    /// </summary>
    private async Task<string> ProcessRagActionAsync(ActionExecutionResult actionResult, Guid datasetId)
    {
        if (!actionResult.Success || actionResult.Result == null)
            return string.Empty;

        var config = actionResult.Result as RagActionConfigDto ?? new RagActionConfigDto();
        var response = new System.Text.StringBuilder();

        // TODO: Implement actual RAG search using the query from config
        // This would call FindSimilarChunksAsync with config.Query

        return response.ToString();
    }

    /// <summary>
    /// Processes an appointment action
    /// </summary>
    private async Task<string> ProcessAppointmentActionAsync(ActionExecutionResult actionResult)
    {
        if (!actionResult.Success || actionResult.Result == null)
            return string.Empty;

        var config = actionResult.Result as AppointmentActionConfigDto ?? new AppointmentActionConfigDto();

        // TODO: Implement appointment handling based on config.Step

        return string.Empty;
    }

    /// <summary>
    /// Processes a field collection action
    /// Collects form fields by name, storing user input as field values
    /// </summary>
    private async Task<string> ProcessFieldCollectionAsync(
        ActionExecutionResult actionResult,
        ChatSession chatSession,
        string userPrompt)
    {
        if (!actionResult.Success || actionResult.Result == null)
        {
            Logger.Error("ProcessFieldCollectionAsync: Action result failed or null");
            return "Error processing field collection.";
        }

        var config = actionResult.Result as FieldCollectionActionConfigDto;

        if (config == null)
        {
            Logger.Error("ProcessFieldCollectionAsync: Failed to deserialize FieldCollectionActionConfigDto");
            return "Error: Field collection configuration is missing.";
        }

        Logger.Info($"ProcessFieldCollectionAsync: Config received - InitialMessage: {config.InitialMessage}, Fields: {config.Fields?.Length ?? 0} chars, StorageKey: {config.StorageKey}");

        // Get field definitions from JSON config string
        IFieldCollectionService fieldCollectionService = null;
        try
        {
            fieldCollectionService = IocManager.Instance.Resolve<IFieldCollectionService>();
        }
        catch (Exception ex)
        {
            Logger.Error($"ProcessFieldCollectionAsync: Failed to resolve IFieldCollectionService - {ex.Message}");
            return "Error: Field collection service not available.";
        }

        if (fieldCollectionService == null)
        {
            Logger.Error("ProcessFieldCollectionAsync: IFieldCollectionService resolved to null");
            return "Error: Field collection service not available.";
        }

        List<FieldDefinitionDto> fields = new();
        try
        {
            fields = fieldCollectionService.DeserializeFields(config.Fields);
            Logger.Info($"ProcessFieldCollectionAsync: Deserialized {fields.Count} fields: {string.Join(", ", fields.Select(f => f.FieldName))}");
        }
        catch (Exception ex)
        {
            Logger.Error($"ProcessFieldCollectionAsync: Failed to deserialize fields - {ex.Message}");
            return "Error: Failed to parse field definitions.";
        }

        if (fields.Count == 0)
        {
            Logger.Warn("ProcessFieldCollectionAsync: No fields deserialized");
            return config.InitialMessage ?? "Please provide information.";
        }

        // Load collected data by FIELD NAME from previous turns
        Dictionary<string, string> collectedData = new();
        if (chatSession != null && !string.IsNullOrEmpty(chatSession.CollectedFieldsJson))
        {
            try
            {
                collectedData = JsonSerializer.Deserialize<Dictionary<string, string>>(
                    chatSession.CollectedFieldsJson) ?? new();
                Logger.Info($"ProcessFieldCollectionAsync: Loaded collected fields: {string.Join(", ", collectedData.Keys)}");
            }
            catch (Exception ex)
            {
                Logger.Warn($"ProcessFieldCollectionAsync: Failed to deserialize CollectedFieldsJson - {ex.Message}");
                collectedData = new();
            }
        }
        // Fallback: check legacy AppointmentNotes
        else if (chatSession != null && !string.IsNullOrEmpty(chatSession.AppointmentNotes))
        {
            try
            {
                collectedData = JsonSerializer.Deserialize<Dictionary<string, string>>(
                    chatSession.AppointmentNotes) ?? new();
                Logger.Info($"ProcessFieldCollectionAsync: Loaded legacy AppointmentNotes fields: {string.Join(", ", collectedData.Keys)}");
            }
            catch (Exception ex)
            {
                Logger.Warn($"ProcessFieldCollectionAsync: Failed to deserialize AppointmentNotes - {ex.Message}");
                collectedData = new();
            }
        }

        var response = new System.Text.StringBuilder();

        // Detect if this is the FIRST TURN (never been in field collection before)
        bool isFirstTurn = chatSession == null || chatSession.AppointmentStatus != "field_collecting";

        Logger.Info($"ProcessFieldCollectionAsync: isFirstTurn={isFirstTurn}, Status={chatSession?.AppointmentStatus}, CollectedCount={collectedData.Count}");

        // FIRST TURN: Show initial message and prepare for field collection
        if (isFirstTurn)
        {
            response.AppendLine(config.InitialMessage);
            response.AppendLine();
            Logger.Info("ProcessFieldCollectionAsync: First turn - showing initial message");

            if (chatSession != null)
            {
                chatSession.AppointmentStatus = "field_collecting";
                // Initialize as empty dict (no fields collected yet)
                chatSession.CollectedFieldsJson = JsonSerializer.Serialize(new Dictionary<string, string>());
                Logger.Info("ProcessFieldCollectionAsync: Initialized field collection mode");
            }
        }
        // SUBSEQUENT TURNS: Capture user input for the next uncollected field
        else
        {
            // Find the first uncollected field BY NAME
            var nextUncollectedField = fields.FirstOrDefault(f => !collectedData.ContainsKey(f.FieldName));

            if (nextUncollectedField != null && !string.IsNullOrEmpty(userPrompt))
            {
                // Store the user input with the FIELD NAME as key
                collectedData[nextUncollectedField.FieldName] = userPrompt;
                Logger.Info($"ProcessFieldCollectionAsync: Captured field '{nextUncollectedField.FieldName}' = '{userPrompt}'");

                // Save immediately
                if (chatSession != null)
                {
                    chatSession.CollectedFieldsJson = JsonSerializer.Serialize(collectedData);
                    Logger.Info($"ProcessFieldCollectionAsync: Saved collected data - now have: {string.Join(", ", collectedData.Keys)}");
                }
            }
            else if (nextUncollectedField == null)
            {
                Logger.Info("ProcessFieldCollectionAsync: No uncollected fields found (all collected)");
            }
            else
            {
                Logger.Warn("ProcessFieldCollectionAsync: User prompt is empty");
            }
        }

        // Check if all required fields are collected
        bool allCollected = false;
        try
        {
            allCollected = fieldCollectionService.AreAllFieldsCollected(fields, collectedData);
            Logger.Info($"ProcessFieldCollectionAsync: All fields collected? {allCollected} (Have {collectedData.Count}/{fields.Count})");
        }
        catch (Exception ex)
        {
            Logger.Error($"ProcessFieldCollectionAsync: Error checking if all fields collected - {ex.Message}");
            allCollected = false;
        }

        // ALL FIELDS COLLECTED: Show completion message
        if (allCollected)
        {
            var completionMessage = config.CompletionMessage ?? "Thank you!";

            // Replace {fieldName} placeholders with actual collected values
            foreach (var field in fields)
            {
                if (collectedData.TryGetValue(field.FieldName, out var value))
                {
                    completionMessage = completionMessage.Replace($"{{{field.FieldName}}}", value);
                }
            }

            response.Append(completionMessage);

            // Mark collection as complete and store individual fields
            if (chatSession != null)
            {
                chatSession.CollectedFieldsJson = JsonSerializer.Serialize(collectedData);
                chatSession.AppointmentStatus = "field_collection_complete";
                chatSession.ActivePathId = null;
                Logger.Info($"ProcessFieldCollectionAsync: Collection complete. Final data: {string.Join(", ", collectedData.Select(kvp => $"{kvp.Key}={kvp.Value}"))}");

                // Map collected fields to ChatSession properties (by field name)
                foreach (var kvp in collectedData)
                {
                    switch (kvp.Key.ToLower())
                    {
                        case "customerfullname":
                        case "name":
                            chatSession.Name = kvp.Value;
                            break;
                        case "customeremail":
                        case "email":
                            chatSession.Email = kvp.Value;
                            break;
                        case "customerphone":
                        case "phone":
                            chatSession.Phone = kvp.Value;
                            break;
                        case "postalcode":
                            chatSession.PostalCode = kvp.Value;
                            break;
                        case "county":
                            chatSession.County = kvp.Value;
                            break;
                        case "appointmenttype":
                        case "appointmentstatus":
                            chatSession.AppointmentStatus = kvp.Value;
                            break;
                        case "preferreddate":
                            if (DateTime.TryParse(kvp.Value, out var parsedDate))
                                chatSession.PreferredAppointmentDateTime = parsedDate;
                            break;
                    }
                }
            }
        }
        // STILL COLLECTING: Show prompt for next field
        else
        {
            string nextFieldPrompt = "";
            try
            {
                nextFieldPrompt = fieldCollectionService.GetNextFieldPrompt(fields, collectedData);
                Logger.Info($"ProcessFieldCollectionAsync: Next field prompt: {nextFieldPrompt}");
            }
            catch (Exception ex)
            {
                Logger.Error($"ProcessFieldCollectionAsync: Error getting next field prompt - {ex.Message}");
                nextFieldPrompt = "Please provide information.";
            }

            response.Append(nextFieldPrompt);
        }

        // ALWAYS save to ensure persistence
        if (chatSession != null)
        {
            chatSession.CollectedFieldsJson = JsonSerializer.Serialize(collectedData);
            Logger.Info($"ProcessFieldCollectionAsync: Final save complete - {collectedData.Count} fields stored");
        }

        var result = response.ToString();
        Logger.Info($"ProcessFieldCollectionAsync: Returning response ({result.Length} chars)");
        return result;
    }

    /// <summary>
    /// Processes an image classification action by calling Vision AI
    /// Stores classification result in context and evaluates nested paths
    /// </summary>
    private async Task<AgentResponseDto> ProcessImageClassifyActionAsync(
        ActionDto action,
        Dictionary<string, object> context,
        Dataset dataset,
        List<ImageInputDto> images,
        WebChatAgentLogicDto logic,
        ChatSession chatSession,
        DebugContextDto debugContext)
    {
        try
        {
            Logger.Info($"ProcessImageClassifyActionAsync: Starting image classification");

            // Validate images were provided
            if (images == null || images.Count == 0)
            {
                Logger.Warn("ProcessImageClassifyActionAsync: No images provided");
                return new WebChatAgentResponseDto
                {
                    Success = false,
                    ErrorMessage = "No image provided for classification. Please upload an image.",
                    ChatSessionId = chatSession?.Id ?? Guid.Empty
                };
            }

            Logger.Info($"ProcessImageClassifyActionAsync: Received {images.Count} image(s)");

            // Deserialize config from JSON string
            ImageClassifyActionConfigDto config;
            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                config = JsonSerializer.Deserialize<ImageClassifyActionConfigDto>(action.Config ?? "{}", options);

                if (config == null)
                {
                    throw new Exception("Failed to deserialize configuration");
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"ProcessImageClassifyActionAsync: Failed to deserialize ImageClassifyActionConfigDto - {ex.Message}");
                return new WebChatAgentResponseDto
                {
                    Success = false,
                    ErrorMessage = "Image classification configuration is invalid.",
                    ChatSessionId = chatSession?.Id ?? Guid.Empty
                };
            }

            Logger.Info($"ProcessImageClassifyActionAsync: Domain='{config.ClassificationDomain}', Threshold={config.MinimumConfidenceThreshold}");

            // Resolve image classification service
            IImageClassificationService classificationService;
            try
            {
                classificationService = IocManager.Instance.Resolve<IImageClassificationService>();
            }
            catch (Exception ex)
            {
                Logger.Error($"ProcessImageClassifyActionAsync: Failed to resolve IImageClassificationService - {ex.Message}");
                return new WebChatAgentResponseDto
                {
                    Success = false,
                    ErrorMessage = "Image classification service is not available.",
                    ChatSessionId = chatSession?.Id ?? Guid.Empty
                };
            }

            // Classify the image
            ImageClassificationResultDto classificationResult;
            try
            {
                Logger.Info($"ProcessImageClassifyActionAsync: Calling Vision AI to classify image");
                classificationResult = await classificationService.ClassifyImageAsync(
                    images[0].ImageBase64,
                    config.ClassificationDomain,
                    config.ExpectedClassifications,
                    config.AnalysisPrompt,
                    config.MinimumConfidenceThreshold
                );

                Logger.Info($"ProcessImageClassifyActionAsync: Classification result - Id='{classificationResult.ClassificationId}', Confidence={classificationResult.Confidence}, Severity='{classificationResult.Severity}'");
            }
            catch (Exception ex)
            {
                Logger.Error($"ProcessImageClassifyActionAsync: Vision AI classification failed - {ex.Message}", ex);
                _debugService.RecordWarning(debugContext, $"Image classification failed: {ex.Message}");

                return new WebChatAgentResponseDto
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                    ChatSessionId = chatSession?.Id ?? Guid.Empty
                };
            }

            // Store classification result in context for nested path evaluation
            var outputVar = config.OutputVar ?? "classificationResult";
            context[outputVar] = classificationResult;
            context["classificationId"] = classificationResult.ClassificationId;
            context["classificationName"] = classificationResult.ClassificationName;
            context["classificationConfidence"] = classificationResult.Confidence;
            context["classificationSeverity"] = classificationResult.Severity;
            context["classificationDescription"] = classificationResult.Description;

            Logger.Info($"ProcessImageClassifyActionAsync: Stored classification in context with OutputVar='{outputVar}'");
            _debugService.RecordWarning(debugContext, $"Image classified as: {classificationResult.ClassificationName} ({classificationResult.Confidence:P0} confidence)");

            // Find matching nested path from the parent logic's nested paths
            var executedPath = logic.Paths?.FirstOrDefault(p => p.Actions?.Any(a => a == action) ?? false);

            if (executedPath?.NestedPaths == null || executedPath.NestedPaths.Count == 0)
            {
                Logger.Warn("ProcessImageClassifyActionAsync: No nested paths defined for image classification action");
                return new WebChatAgentResponseDto
                {
                    Success = true,
                    MessageText = $"**Image Analysis Result:**\n- Classification: {classificationResult.ClassificationName}\n- Confidence: {classificationResult.Confidence:P0}\n- Severity: {classificationResult.Severity}\n\n{classificationResult.Description}",
                    UserPrompt = $"Analyze this image: {images[0].FileName}",
                    ChatSessionId = chatSession?.Id ?? Guid.Empty,
                    Images = images.Select(img => new WebChatImageDto
                    {
                        ImageBase64 = img.ImageBase64,
                        MimeType = img.MimeType,
                        FileName = img.FileName,
                        Width = img.Width,
                        Height = img.Height
                    }).ToList()
                };
            }

            Logger.Info($"ProcessImageClassifyActionAsync: Found {executedPath.NestedPaths.Count} nested paths - evaluating");

            // Find and execute matching nested path
            foreach (var nestedPath in executedPath.NestedPaths)
            {
                // Check if this nested path's conditions match the classification
                bool pathMatches = false;

                if (nestedPath.Conditions != null && nestedPath.Conditions.Count > 0)
                {
                    pathMatches = _logicEngine.EvaluateCondition(
                        nestedPath.Conditions[0],
                        classificationResult.ClassificationId,
                        context);

                    Logger.Info($"ProcessImageClassifyActionAsync: Nested path '{nestedPath.Name}' condition evaluated: {pathMatches}");
                }
                else
                {
                    // No conditions means path always executes
                    pathMatches = true;
                    Logger.Info($"ProcessImageClassifyActionAsync: Nested path '{nestedPath.Name}' has no conditions - executing");
                }

                if (pathMatches)
                {
                    Logger.Info($"ProcessImageClassifyActionAsync: Executing nested path '{nestedPath.Name}'");
                    _debugService.RecordPathExecution(debugContext, nestedPath.Name, nestedPath.Id);

                    // Execute the nested path's actions
                    var response = new WebChatAgentResponseDto
                    {
                        Success = true,
                        UserPrompt = $"Analyze this image: {images[0].FileName}",
                        ChatSessionId = chatSession?.Id ?? Guid.Empty,
                        MessageText = string.Empty,
                        SourceReferences = new List<SourceReferenceDto>(),
                        SuggestedFollowUps = new List<string>(),
                        Images = images.Select(img => new WebChatImageDto
                        {
                            ImageBase64 = img.ImageBase64,
                            MimeType = img.MimeType,
                            FileName = img.FileName,
                            Width = img.Width,
                            Height = img.Height
                        }).ToList()
                    };

                    // Execute each action in the nested path
                    if (nestedPath.Actions != null && nestedPath.Actions.Count > 0)
                    {
                        foreach (var nestedAction in nestedPath.Actions)
                        {
                            try
                            {
                                Logger.Info($"ProcessImageClassifyActionAsync: Executing action type '{nestedAction.Type}' in nested path");
                                _debugService.RecordActionExecution(debugContext, nestedAction.Type);

                                var actionResult = await ExecuteActionAsync(nestedAction, context, dataset);

                                // Process the action result based on type
                                if (nestedAction.Type?.ToLower() == "rag")
                                {
                                    response.MessageText += await ProcessRagActionAsync(actionResult, dataset.Id);
                                }
                                else if (nestedAction.Type?.ToLower() == "appointment")
                                {
                                    response.MessageText += await ProcessAppointmentActionAsync(actionResult);
                                }
                                else if (nestedAction.Type?.ToLower() == "fieldcollection")
                                {
                                    response.MessageText += await ProcessFieldCollectionAsync(actionResult, chatSession, "");
                                }
                                else if (nestedAction.Type?.ToLower() == "redirect")
                                {
                                    response.MessageText += ProcessRedirectAction(actionResult);
                                }
                            }
                            catch (Exception ex)
                            {
                                Logger.Error($"ProcessImageClassifyActionAsync: Error executing nested action: {ex.Message}", ex);
                                _debugService.RecordWarning(debugContext, $"Nested action error: {ex.Message}");

                                if (nestedAction.StopOnError)
                                {
                                    throw;
                                }
                            }
                        }
                    }

                    // Prepend classification summary to response
                    var summary = $"**Image Analysis Result:**\n";
                    summary += $"- **Classification:** {classificationResult.ClassificationName}\n";
                    summary += $"- **Confidence:** {classificationResult.Confidence:P0}\n";
                    summary += $"- **Severity:** {classificationResult.Severity}\n";
                    summary += $"- **Description:** {classificationResult.Description}\n\n";

                    if (classificationResult.Alternatives?.Count > 0)
                    {
                        summary += "**Alternative Classifications:**\n";
                        foreach (var alt in classificationResult.Alternatives.Take(2))
                        {
                            summary += $"- {alt.ClassificationName} ({alt.Confidence:P0})\n";
                        }
                        summary += "\n";
                    }

                    response.MessageText = summary + response.MessageText;

                    // Add suggested follow-ups
                    response.SuggestedFollowUps = new List<string>
                    {
                        "Tell me more",
                        "What should I do?",
                        "Any alternatives?"
                    };

                    // Save chat session if provided
                    if (chatSession != null)
                    {
                        try
                        {
                            var chatSessionRepository = IocManager.Instance.Resolve<IRepository<ChatSession, Guid>>();
                            await chatSessionRepository.UpdateAsync(chatSession);
                            Logger.Info("ProcessImageClassifyActionAsync: ChatSession saved");
                        }
                        catch (Exception ex)
                        {
                            Logger.Warn($"ProcessImageClassifyActionAsync: Failed to save ChatSession - {ex.Message}");
                        }
                    }

                    return response;
                }
            }

            // No matching nested path found
            Logger.Warn($"ProcessImageClassifyActionAsync: No matching nested path found for classification '{classificationResult.ClassificationId}'");

            return new WebChatAgentResponseDto
            {
                Success = true,
                MessageText = $"**Image Analysis Result:**\n- Classification: {classificationResult.ClassificationName}\n- Confidence: {classificationResult.Confidence:P0}\n- Severity: {classificationResult.Severity}\n\n{classificationResult.Description}",
                UserPrompt = $"Analyze this image: {images[0].FileName}",
                ChatSessionId = chatSession?.Id ?? Guid.Empty,
                Images = images.Select(img => new WebChatImageDto
                {
                    ImageBase64 = img.ImageBase64,
                    MimeType = img.MimeType,
                    FileName = img.FileName,
                    Width = img.Width,
                    Height = img.Height
                }).ToList()
            };
        }
        catch (UserFriendlyException uex)
        {
            Logger.Warn($"ProcessImageClassifyActionAsync: User-friendly error - {uex.Message}");
            return new WebChatAgentResponseDto
            {
                Success = false,
                ErrorMessage = uex.Message,
                ChatSessionId = chatSession?.Id ?? Guid.Empty
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"ProcessImageClassifyActionAsync: Unexpected error - {ex.Message}", ex);
            return new WebChatAgentResponseDto
            {
                Success = false,
                ErrorMessage = $"Image classification processing failed: {ex.Message}",
                ChatSessionId = chatSession?.Id ?? Guid.Empty
            };
        }
    }

    /// <summary>
    /// Processes a redirect action
    /// </summary>
    private string ProcessRedirectAction(ActionExecutionResult actionResult)
    {
        // TODO: Implement redirect logic

        return string.Empty;
    }

    /// <summary>
    /// Fallback execution using original hard-coded logic
    /// If images are provided, bypasses RAG and uses vision-capable AI instead.
    /// </summary>
    private async Task<AgentResponseDto> ExecuteFallbackAsync(
        Dataset dataset,
        string userPrompt,
        ChatSession chatSession = null,
        PromptAttributesDto promptAttributes = null,
        List<ImageInputDto> images = null)
    {
        // Log if images were provided
        if (images?.Count > 0)
        {
            Logger.Info($"ExecuteFallbackAsync: Received {images.Count} image(s) for vision-enabled chat");
            Logger.Info("ExecuteFallbackAsync: Bypassing RAG - routing to vision-capable AI for image analysis");
            return await HandleImageQueryAsync(dataset, userPrompt, images, chatSession);
        }

        // Check if this is an appointment scheduling query
        //        if (IsAppointmentSchedulingQuery(userPrompt))
        //        {
        //            Logger.Info("Detected appointment scheduling query. Routing to AppointmentLocationService...");
        //            return await HandleAppointmentSchedulingAsync(userPrompt);
        //        }

        // Otherwise, use RAG-based knowledge search
        Logger.Info("Step 1: Searching knowledge base for relevant context...");
        var similarChunks = await SearchKnowledgeAsync(dataset.Id, userPrompt, dataset);

        Logger.Info($"Step 2: Found {similarChunks.Count} relevant chunks. Building RAG context...");

        // Build RAG context from similar chunks
        var ragContext = BuildRagContext(similarChunks);

        // Add session context if available
        if (chatSession != null)
        {
            var sessionInfo = BuildSessionInfo(chatSession);
            ragContext = sessionInfo + "\n\n" + ragContext;
        }

        // Add prompt attributes context if available
        if (promptAttributes != null)
        {
            var attributesInfo = BuildPromptAttributesInfo(promptAttributes);
            if (!string.IsNullOrEmpty(attributesInfo))
            {
                ragContext = attributesInfo + "\n\n" + ragContext;
            }
        }

        // Build augmented prompt with context
        var augmentedPrompt = BuildAugmentedPrompt(dataset, userPrompt, ragContext);

        // Call Claude API with augmented prompt
        Logger.Info("Step 3: Calling Claude AI with augmented prompt...");
        var aiResponse = await CallClaudeAsync(augmentedPrompt);

        if (string.IsNullOrWhiteSpace(aiResponse))
        {
            throw new UserFriendlyException("AI returned empty response.");
        }

        Logger.Info("WebChat agent execution completed successfully.");

        // Build source references for transparency
        var sourceReferences = BuildSourceReferences(similarChunks);

        // Enhance response with source links call-to-action
        var enhancedResponse = EnhanceResponseWithSourceLinks(aiResponse, sourceReferences);

        return new WebChatAgentResponseDto
        {
            Success = true,
            MessageText = enhancedResponse,
            UserPrompt = userPrompt,
            ChatSessionId = chatSession?.Id ?? Guid.Empty,
            HasData = similarChunks.Count > 0,
            SourceReferences = sourceReferences,
            SuggestedFollowUps = new List<string>
            {
                "Tell me more about this",
                "How does this apply to my data?",
                "What are the next steps?"
            },
            Debug = new DebugMetadataDto
            {
                IsDebugMode = true,
                Timestamp = DateTime.UtcNow,
                DetectedIntent = "RAG",
                ExecutedPath = "FallbackRAG",
                SessionState = chatSession?.AppointmentStatus,
                ProcessedInput = userPrompt,
                LogicSummary = "No GuidedFlow topic match and no Agent Logic path — answered with knowledge RAG."
            }
        };
    }

    /// <summary>
    /// Handles image queries by calling Claude's vision API directly
    /// Bypasses RAG since images require vision-capable AI, not vector search
    /// </summary>
    private async Task<AgentResponseDto> HandleImageQueryAsync(
        Dataset dataset,
        string userPrompt,
        List<ImageInputDto> images,
        ChatSession chatSession = null)
    {
        try
        {
            Logger.Info($"HandleImageQueryAsync: Processing {images.Count} image(s) with vision AI");

            if (!images.Any())
            {
                throw new UserFriendlyException("No images provided for vision analysis.");
            }

            // Build vision-enabled prompt
            var visionPrompt = BuildVisionPrompt(dataset, userPrompt);

            Logger.Info("HandleImageQueryAsync: Calling Claude vision API with images and text prompt");

            // Call Claude vision API with images
            var aiResponse = await CallClaudeVisionAsync(visionPrompt, images);

            if (string.IsNullOrWhiteSpace(aiResponse))
            {
                throw new UserFriendlyException("AI returned empty response for image analysis.");
            }

            Logger.Info("HandleImageQueryAsync: Vision analysis completed successfully");

            // Update chat session if available
            if (chatSession != null)
            {
                chatSession.LastActivityAt = DateTime.UtcNow;
                var chatSessionRepository = IocManager.Instance.Resolve<IRepository<ChatSession, Guid>>();
                await chatSessionRepository.UpdateAsync(chatSession);
            }

            return new WebChatAgentResponseDto
            {
                Success = true,
                MessageText = aiResponse,
                UserPrompt = userPrompt,
                ChatSessionId = chatSession?.Id ?? Guid.Empty,
                HasData = true,
                SuggestedFollowUps = new List<string>
                {
                    "Tell me more about what you see",
                    "Analyze this differently",
                    "What else can you see?"
                }
            };
        }
        catch (UserFriendlyException uex)
        {
            Logger.Warn($"User-friendly error in image query handling: {uex.Message}");
            return new WebChatAgentResponseDto
            {
                Success = false,
                ErrorMessage = uex.Message,
                UserPrompt = userPrompt,
                ChatSessionId = chatSession?.Id ?? Guid.Empty
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"Error handling image query: {ex.Message}", ex);
            return new WebChatAgentResponseDto
            {
                Success = false,
                ErrorMessage = $"Failed to process image query: {ex.Message}",
                UserPrompt = userPrompt,
                ChatSessionId = chatSession?.Id ?? Guid.Empty
            };
        }
    }

    /// <summary>
    /// Builds a prompt optimized for vision analysis
    /// Includes system prompt and user's question about the images
    /// </summary>
    private string BuildVisionPrompt(Dataset dataset, string userPrompt)
    {
        var promptBuilder = new System.Text.StringBuilder();

        // Add system prompt
        if (!string.IsNullOrWhiteSpace(dataset.SystemPrompt))
        {
            promptBuilder.AppendLine(dataset.SystemPrompt);
            promptBuilder.AppendLine();
        }

        // Add vision context
        promptBuilder.AppendLine("=== VISION ANALYSIS CONTEXT ===");
        promptBuilder.AppendLine("You are analyzing image(s) provided by the user.");
        promptBuilder.AppendLine("Provide detailed, accurate analysis of what you see in the image(s).");
        promptBuilder.AppendLine("=== END VISION CONTEXT ===");
        promptBuilder.AppendLine();

        promptBuilder.AppendLine("USER REQUEST:");
        promptBuilder.AppendLine(userPrompt);
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("Please provide a comprehensive analysis of the image(s) based on the user's request.");

        return promptBuilder.ToString();
    }

    /// <summary>
    /// Calls Azure OpenAI's vision API with images
    /// Encodes images as base64 and sends them along with the text prompt
    /// </summary>
    private async Task<string> CallClaudeVisionAsync(string prompt, List<ImageInputDto> images)
    {
        var apiKey = _appConfiguration["AI:AzureOpenAI:ApiKey"];
        var endpoint = _appConfiguration["AI:AzureOpenAI:Endpoint"]?.TrimEnd('/');
        var deploymentName = _appConfiguration["AI:AzureOpenAI:VisionDeploymentName"] ?? "gpt-4-vision";

        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(endpoint))
        {
            throw new UserFriendlyException("Azure OpenAI API key and endpoint must be configured. Please set 'AI:AzureOpenAI:ApiKey' and 'AI:AzureOpenAI:Endpoint' in configuration.");
        }

        var url = $"{endpoint}/openai/deployments/{deploymentName}/chat/completions?api-version=2024-10-21";

        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Add("api-key", apiKey);

        // Build content array with images and text
        var contentArray = new List<object>();

        // Add all images as vision content blocks
        foreach (var image in images)
        {
            Logger.Info($"CallClaudeVisionAsync: Adding image '{image.FileName}' (type: {image.MimeType})");

            contentArray.Add(new
            {
                type = "image_url",
                image_url = new
                {
                    url = $"data:{image.MimeType ?? "image/jpeg"};base64,{image.ImageBase64}"
                }
            });
        }

        // Add text prompt
        contentArray.Add(new
        {
            type = "text",
            text = prompt
        });

        var requestPayload = new
        {
            messages = new[] { new
            {
                role = "user",
                content = contentArray.ToArray()
            }},
            max_tokens = 2048
        };

        try
        {
            Logger.Info($"CallClaudeVisionAsync: Sending request with {images.Count} image(s) to Azure OpenAI vision API");

            var response = await httpClient.PostAsJsonAsync(url, requestPayload);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Logger.Error($"Azure OpenAI vision API error: {response.StatusCode} - {responseContent}");
                throw new UserFriendlyException($"Vision API call failed: {response.StatusCode}");
            }

            var azureResponse = JsonSerializer.Deserialize<AzureOpenAiChatResponse>(responseContent);
            var messageText = azureResponse?.choices?.FirstOrDefault()?.message?.content?.Trim();

            if (string.IsNullOrWhiteSpace(messageText))
            {
                throw new UserFriendlyException("Vision API returned empty response content.");
            }

            Logger.Info("CallClaudeVisionAsync: Vision analysis completed successfully");
            return messageText;
        }
        catch (HttpRequestException ex)
        {
            Logger.Error($"HTTP request error calling vision API: {ex.Message}", ex);
            throw new UserFriendlyException($"Failed to connect to vision API: {ex.Message}");
        }
    }

    /// <summary>
    /// Azure OpenAI Chat completion response model
    /// </summary>
    private class AzureOpenAiChatResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("choices")]
        public List<ChatChoice> choices { get; set; }
    }

    /// <summary>
    /// Chat completion choice model
    /// </summary>
    private class ChatChoice
    {
        [System.Text.Json.Serialization.JsonPropertyName("message")]
        public ChatMessage message { get; set; }
    }

    /// <summary>
    /// Chat message model
    /// </summary>
    private class ChatMessage
    {
        [System.Text.Json.Serialization.JsonPropertyName("content")]
        public string content { get; set; }
    }

    /// <summary>
    /// Builds session information string for RAG context
    /// </summary>
    private string BuildSessionInfo(ChatSession session)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== CUSTOMER SESSION CONTEXT ===");

        if (!string.IsNullOrWhiteSpace(session.Name))
            sb.AppendLine($"Customer: {session.Name}");

        if (!string.IsNullOrWhiteSpace(session.Email))
            sb.AppendLine($"Email: {session.Email}");

        if (!string.IsNullOrWhiteSpace(session.Phone))
            sb.AppendLine($"Phone: {session.Phone}");

        if (!string.IsNullOrWhiteSpace(session.PostalCode))
            sb.AppendLine($"Postal Code: {session.PostalCode}");

        if (!string.IsNullOrWhiteSpace(session.County))
            sb.AppendLine($"County: {session.County}");

        var duration = (int)(DateTime.UtcNow - session.CreationTime).TotalMinutes;
        sb.AppendLine($"Session Duration: {duration} minutes");

        if (!string.IsNullOrWhiteSpace(session.AppointmentStatus))
            sb.AppendLine($"Appointment Status: {session.AppointmentStatus}");

        sb.AppendLine("=== END SESSION CONTEXT ===");

        return sb.ToString();
    }

    /// <summary>
    /// Builds prompt attributes information string for RAG context
    /// </summary>
    private string BuildPromptAttributesInfo(PromptAttributesDto attributes)
    {
        if (attributes == null)
            return string.Empty;

        var sb = new System.Text.StringBuilder();

        // Only add section if there's actual data
        var hasData = false;

        if (!string.IsNullOrEmpty(attributes.UseCase))
        {
            sb.AppendLine("=== REQUEST CONTEXT ===");
            sb.AppendLine($"Use Case: {attributes.UseCase}");
            hasData = true;
        }

        // Add string attributes
        if (attributes.StringAttributes?.Count > 0)
        {
            if (!hasData)
                sb.AppendLine("=== REQUEST ATTRIBUTES ===");
            hasData = true;

            foreach (var kvp in attributes.StringAttributes)
            {
                sb.AppendLine($"{kvp.Key}: {kvp.Value}");
            }
        }

        // Add numeric attributes
        if (attributes.NumericAttributes?.Count > 0)
        {
            if (!hasData)
                sb.AppendLine("=== REQUEST ATTRIBUTES ===");
            hasData = true;

            foreach (var kvp in attributes.NumericAttributes)
            {
                sb.AppendLine($"{kvp.Key}: {kvp.Value}");
            }
        }

        // Add boolean attributes (only show true values as they're typically flags)
        if (attributes.BooleanAttributes?.Count > 0)
        {
            foreach (var kvp in attributes.BooleanAttributes.Where(x => x.Value))
            {
                if (!hasData)
                {
                    sb.AppendLine("=== REQUEST ATTRIBUTES ===");
                    hasData = true;
                }
                sb.AppendLine($"Flag: {kvp.Key}");
            }
        }

        // Add date/time attributes
        if (attributes.DateTimeAttributes?.Count > 0)
        {
            if (!hasData)
                sb.AppendLine("=== REQUEST ATTRIBUTES ===");
            hasData = true;

            foreach (var kvp in attributes.DateTimeAttributes)
            {
                sb.AppendLine($"{kvp.Key}: {kvp.Value:O}");
            }
        }

        // Add complex attributes summary
        if (attributes.ComplexAttributes?.Count > 0)
        {
            if (!hasData)
                sb.AppendLine("=== REQUEST ATTRIBUTES ===");
            hasData = true;

            foreach (var kvp in attributes.ComplexAttributes)
            {
                sb.AppendLine($"{kvp.Key}: [complex object]");
            }
        }

        // Add array attributes summary
        if (attributes.ArrayAttributes?.Count > 0)
        {
            if (!hasData)
                sb.AppendLine("=== REQUEST ATTRIBUTES ===");
            hasData = true;

            foreach (var kvp in attributes.ArrayAttributes)
            {
                sb.AppendLine($"{kvp.Key}: [array]");
            }
        }

        if (hasData)
            sb.AppendLine("=== END REQUEST CONTEXT ===");

        return sb.ToString();
    }

    /// <summary>
    /// Parses agent logic JSON configuration
    /// </summary>
    private WebChatAgentLogicDto ParseAgentLogic(string agentLogicJson)
    {
        if (string.IsNullOrWhiteSpace(agentLogicJson))
            return null;

        try
        {
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                Converters = { new DecisionPathListConverter() }
            };
            return JsonSerializer.Deserialize<WebChatAgentLogicDto>(agentLogicJson, options);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to parse agent logic: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Parses string replacements from JSON configuration into a dictionary
    /// </summary>
    private Dictionary<string, string> ParseStringReplacements(string stringReplacementsJson)
    {
        if (string.IsNullOrWhiteSpace(stringReplacementsJson))
            return null;

        try
        {
            var replacements = JsonSerializer.Deserialize<List<StringReplacementDto>>(
                stringReplacementsJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (replacements == null || replacements.Count == 0)
                return null;

            return replacements.ToDictionary(r => r.Name, r => r.Value);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to parse string replacements: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Detects if the user query is asking about appointment scheduling.
    /// </summary>
    private bool IsAppointmentSchedulingQuery(string userPrompt)
    {
        if (string.IsNullOrWhiteSpace(userPrompt))
            return false;

        var promptLower = userPrompt.ToLower().Trim();

        var appointmentKeywords = new[]
        {
            "schedule", "appointment", "free quote", "book appointment", "reserve",
            "availability", "available time", "when can", "can i see you",
            "meeting", "consult", "consultation", "visit", "see you",
            "walk-in", "walkthrough", "home visit", "site visit"
        };

        return appointmentKeywords.Any(keyword => promptLower.Contains(keyword));
    }

    /// <summary>
    /// Handles appointment scheduling queries by routing to the appointment location service.
    /// </summary>
    private async Task<AgentResponseDto> HandleAppointmentSchedulingAsync(string userPrompt)
    {
        try
        {
            Logger.Info("Handling appointment scheduling request...");

            var postalCodes = await _appointmentLocationService.GetPostalCodesAsync();

            if (postalCodes == null || postalCodes.Count == 0)
            {
                return CreateAppointmentResponse(
                    false,
                    "I'm sorry, but we don't currently have any locations available for scheduling appointments. " +
                    "Please contact our main office directly for more information.",
                    userPrompt);
            }

            var responseText = BuildAppointmentSchedulingPrompt(postalCodes, null, null);

            return CreateAppointmentResponse(
                true,
                responseText,
                userPrompt,
                postalCodes.Select(pc => new AvailableLocationDto
                {
                    Id = pc.Id,
                    Code = pc.Code,
                    Description = pc.Description
                }).ToList());
        }
        catch (Exception ex)
        {
            Logger.Error($"Error handling appointment scheduling: {ex.Message}", ex);
            return CreateAppointmentResponse(
                false,
                $"I encountered an error while processing your appointment request: {ex.Message}",
                userPrompt);
        }
    }

    /// <summary>
    /// Builds a friendly prompt asking for postal code selection.
    /// </summary>
    private string BuildAppointmentSchedulingPrompt(List<PostalCodeDto> postalCodes, List<CountyDto> counties, List<StoreDto> stores)
    {
        var response = new System.Text.StringBuilder();

        if (counties == null)
        {
            response.AppendLine("??? **Let's Schedule Your Appointment!**");
            response.AppendLine();
            response.AppendLine("I'd be happy to help you schedule an appointment. We have service locations in the following areas:");
            response.AppendLine();

            if (postalCodes != null && postalCodes.Count > 0)
            {
                response.AppendLine("**Available Postal Codes:**");
                response.AppendLine();
                foreach (var pc in postalCodes)
                {
                    response.AppendLine($"� **{pc.Code}** - {pc.Description}");
                }
                response.AppendLine();
                response.AppendLine("Please let me know which postal code you'd like to schedule in, and I'll show you the available counties.");
            }
        }
        else if (stores == null)
        {
            if (counties.Count == 1)
            {
                response.AppendLine($"? Great! I found {counties[0].Name} for that postal code.");
                response.AppendLine();
                response.AppendLine("Now let me show you the available store locations:");
            }
            else
            {
                response.AppendLine("?? **Select Your County**");
                response.AppendLine();
                response.AppendLine($"We have multiple counties in that postal code:");
                response.AppendLine();
                foreach (var county in counties)
                {
                    response.AppendLine($"� **{county.Name}**");
                }
                response.AppendLine();
                response.AppendLine("Which county would you prefer?");
            }
        }
        else
        {
            response.AppendLine("?? **Available Store Locations**");
            response.AppendLine();
            response.AppendLine("Here are the locations where you can schedule an appointment:");
            response.AppendLine();

            foreach (var store in stores)
            {
                response.AppendLine($"**{store.Name}**");
                response.AppendLine($"?? {store.Address}");
                response.AppendLine($"?? {store.Phone}");
                if (!string.IsNullOrEmpty(store.Email))
                {
                    response.AppendLine($"?? {store.Email}");
                }
                response.AppendLine();
            }

            response.AppendLine("Please let me know which location you'd like to visit, and I'll help you schedule the appointment!");
        }

        return response.ToString();
    }

    /// <summary>
    /// Creates a standardized appointment response.
    /// </summary>
    private WebChatAgentResponseDto CreateAppointmentResponse(
        bool success,
        string messageText,
        string userPrompt,
        List<AvailableLocationDto> availableLocations = null)
    {
        return new WebChatAgentResponseDto
        {
            Success = success,
            MessageText = messageText,
            UserPrompt = userPrompt,
            HasData = availableLocations?.Count > 0,
            AvailableLocations = availableLocations,
            SuggestedFollowUps = new List<string>
            {
                "Show me another postal code",
                "What are your hours?",
                "Do you offer virtual consultations?"
            }
        };
    }

    /// <summary>
    /// Searches the knowledge base for chunks similar to the user prompt.
    /// </summary>
    private async Task<List<KnowledgeChunkDto>> SearchKnowledgeAsync(Guid datasetId, string searchText, Dataset dataset)
    {
        try
        {
            var dynamicReplacements = ParseStringReplacements(dataset?.StringReplacements);
            var expandedSearchText = ExpandQuery(searchText, dynamicReplacements);

            Logger.Info($"SearchKnowledgeAsync: Original query='{searchText}', Expanded='{expandedSearchText}'");
            Logger.Info($"SearchKnowledgeAsync: Dataset={dataset?.Name ?? "NULL"}, DatasetId={datasetId}");
            Logger.Info($"SearchKnowledgeAsync: DynamicReplacements count={dynamicReplacements?.Count ?? 0}");

            var input = new FindSimilarChunksInput
            {
                SearchText = expandedSearchText,
                DatasetId = datasetId,
                TopK = 5,
                SimilarityThreshold = 0.45f
            };

            Logger.Info($"SearchKnowledgeAsync: Calling FindSimilarChunksAsync with TopK={input.TopK}, Threshold={input.SimilarityThreshold}");

            var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(input);

            if (results.Count == 0)
            {
                Logger.Warn($"SearchKnowledgeAsync: NO RESULTS FOUND for query: '{searchText}' (expanded: '{expandedSearchText}')");
                Logger.Warn($"SearchKnowledgeAsync: This could mean: 1) No chunks in dataset, 2) No embeddings calculated, 3) Threshold too high, 4) Poor semantic match");
            }
            else
            {
                Logger.Info($"SearchKnowledgeAsync: Found {results.Count} results for query: '{searchText}' (expanded: '{expandedSearchText}')");
                for (int i = 0; i < results.Count; i++)
                {
                    var preview = results[i].ChunkText.Length > 100 ? results[i].ChunkText.Substring(0, 100) + "..." : results[i].ChunkText;
                    Logger.Info($"SearchKnowledgeAsync: Result {i + 1}: {preview}");
                }
            }

            return results ?? new List<KnowledgeChunkDto>();
        }
        catch (Exception ex)
        {
            Logger.Error($"SearchKnowledgeAsync: Vector search FAILED: {ex.Message}", ex);
            Logger.Error($"SearchKnowledgeAsync: Stack trace: {ex.StackTrace}");
            Logger.Warn($"SearchKnowledgeAsync: Continuing without knowledge context.");
            return new List<KnowledgeChunkDto>();
        }
    }

    /// <summary>
    /// Expands vague or generic queries to more specific search terms.
    /// Uses only dataset-configured string replacements to transform queries.
    /// All expansion logic is now driven by configuration, not hard-coded keywords.
    /// </summary>
    private string ExpandQuery(string query, Dictionary<string, string> dynamicReplacements = null)
    {
        if (string.IsNullOrWhiteSpace(query))
            return query;

        var queryLower = query.ToLower().Trim();

        // Apply dynamic replacements from dataset configuration if provided
        if (dynamicReplacements != null && dynamicReplacements.Count > 0)
        {
            foreach (var replacement in dynamicReplacements)
            {
                queryLower = queryLower.Replace(replacement.Key.ToLower(), replacement.Value.ToLower());
            }
        }

        Logger.Info($"Query expansion: '{query}' → '{queryLower}'");
        return queryLower;
    }

    /// <summary>
    /// Builds a formatted context string from knowledge chunks.
    /// </summary>
    private string BuildRagContext(List<KnowledgeChunkDto> chunks)
    {
        if (chunks == null || chunks.Count == 0)
        {
            return string.Empty;
        }

        var contextBuilder = new System.Text.StringBuilder();
        contextBuilder.AppendLine("=== COMPANY KNOWLEDGE BASE ===");
        contextBuilder.AppendLine("The following information describes the company's products, services, and locations:");
        contextBuilder.AppendLine();

        for (int i = 0; i < chunks.Count; i++)
        {
            contextBuilder.AppendLine($"[Reference {i + 1}] {chunks[i].ChunkText}");
            contextBuilder.AppendLine();
        }

        contextBuilder.AppendLine("=== END KNOWLEDGE BASE ===");

        return contextBuilder.ToString();
    }

    /// <summary>
    /// Builds source references from knowledge chunks for transparency.
    /// </summary>
    private List<SourceReferenceDto> BuildSourceReferences(List<KnowledgeChunkDto> chunks)
    {
        if (chunks == null || chunks.Count == 0)
            return new List<SourceReferenceDto>();

        var references = new List<SourceReferenceDto>();

        foreach (var chunk in chunks)
        {
            var sourceTitle = ExtractSourceTitle(chunk.Source, chunk.SourceType);

            references.Add(new SourceReferenceDto
            {
                Source = chunk.Source,
                SourceType = chunk.SourceType.ToString(),
                ChunkText = chunk.ChunkText,
                SourceTitle = sourceTitle
            });
        }

        return references;
    }

    /// <summary>
    /// Enhances the AI response with call-to-action links to source URLs.
    /// </summary>
    private string EnhanceResponseWithSourceLinks(string aiResponse, List<SourceReferenceDto> sourceReferences)
    {
        if (sourceReferences == null || sourceReferences.Count == 0)
            return aiResponse;

        var urlSources = sourceReferences
            .Where(s => !string.IsNullOrEmpty(s.Source) && s.Source.StartsWith("http"))
            .DistinctBy(s => s.Source)
            .ToList();

        if (urlSources.Count == 0)
            return aiResponse;

        var callToAction = new System.Text.StringBuilder();
        callToAction.AppendLine();
        callToAction.AppendLine("---");
        callToAction.AppendLine();
        callToAction.AppendLine("**Learn more from the sources:**");
        callToAction.AppendLine();

        for (int i = 0; i < urlSources.Count; i++)
        {
            var source = urlSources[i];
            var linkText = !string.IsNullOrEmpty(source.SourceTitle) ? source.SourceTitle : "Learn More";
            callToAction.AppendLine($"� [{linkText}]({source.Source})");
        }

        return aiResponse + callToAction.ToString();
    }

    /// <summary>
    /// Extracts a human-readable title from the source URL or identifier.
    /// </summary>
    private string ExtractSourceTitle(string source, object sourceType)
    {
        if (string.IsNullOrEmpty(source))
            return "Unknown Source";

        if (source.StartsWith("http"))
        {
            try
            {
                var uri = new Uri(source);
                var pathSegments = uri.AbsolutePath.TrimEnd('/').Split('/');
                var lastSegment = pathSegments[pathSegments.Length - 1];

                if (!string.IsNullOrEmpty(lastSegment) && lastSegment != "index.html")
                {
                    var title = System.Web.HttpUtility.UrlDecode(lastSegment);
                    title = System.Text.RegularExpressions.Regex.Replace(title, "[-_]", " ");
                    return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(title);
                }

                return uri.Host;
            }
            catch
            {
                return source;
            }
        }

        return source == "Manual Entry" ? "Manually Added" : source;
    }

    /// <summary>
    /// Builds an augmented prompt that includes system prompt, context, and user message.
    /// Includes agent identity context to help resolve possession pronouns correctly.
    /// </summary>
    private string BuildAugmentedPrompt(Dataset dataset, string userPrompt, string ragContext)
    {
        var promptBuilder = new System.Text.StringBuilder();

        // Add system prompt first
        if (!string.IsNullOrWhiteSpace(dataset.SystemPrompt))
        {
            promptBuilder.AppendLine(dataset.SystemPrompt);
            promptBuilder.AppendLine();
        }

        // Add agent identity context to clarify possession pronouns
        // This helps the AI understand that "your" and "our" refer to the business/agent
        promptBuilder.AppendLine("=== AGENT CONTEXT ===");
        promptBuilder.AppendLine("You are a customer service representative for a company.");
        promptBuilder.AppendLine("When the user refers to 'your' or 'our' locations, showrooms, stores, services, or facilities,");
        promptBuilder.AppendLine("they are asking about the company's locations, not the user's personal locations.");
        promptBuilder.AppendLine("Use the knowledge base below to find information about the company's locations and services.");
        promptBuilder.AppendLine("=== END AGENT CONTEXT ===");
        promptBuilder.AppendLine();

        if (!string.IsNullOrWhiteSpace(ragContext))
        {
            promptBuilder.AppendLine(ragContext);
            promptBuilder.AppendLine();
        }

        promptBuilder.AppendLine("USER QUESTION:");
        promptBuilder.AppendLine(userPrompt);
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("Please provide a helpful and accurate answer based on the knowledge base context provided above.");

        return promptBuilder.ToString();
    }

    /// <summary>
    /// Calls the Claude AI API with the augmented prompt.
    /// </summary>
    private async Task<string> CallClaudeAsync(string prompt)
    {
        var apiKey = _appConfiguration["AI:Anthropic:ApiKey"];

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new UserFriendlyException("Anthropic API key not configured. Please set 'AI:Anthropic:ApiKey' in configuration.");
        }

        var endpointUrl = "https://api.anthropic.com/v1/messages";

        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
        httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        var requestPayload = new
        {
            model = "claude-haiku-4-5-20251001",
            max_tokens = 2048,
            messages = new[] { new { role = "user", content = prompt } }
        };

        try
        {
            var response = await httpClient.PostAsJsonAsync(endpointUrl, requestPayload);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Logger.Error($"Claude API error: {response.StatusCode} - {responseContent}");
                throw new UserFriendlyException($"AI API call failed: {response.StatusCode}");
            }

            var anthropicResponse = JsonSerializer.Deserialize<AnthropicApiResponse>(responseContent);
            var messageText = anthropicResponse?.content?.FirstOrDefault()?.text?.Trim();

            if (string.IsNullOrWhiteSpace(messageText))
            {
                throw new UserFriendlyException("AI returned empty response content.");
            }

            return messageText;
        }
        catch (HttpRequestException ex)
        {
            Logger.Error($"HTTP request error calling Claude API: {ex.Message}", ex);
            throw new UserFriendlyException($"Failed to connect to AI service: {ex.Message}");
        }
    }
}

// Your query: "What are your store hours?"
// Step 1: Becomes lowercase: "what are your store hours?"
// Step 2: Checks for "your store" → REPLACED with "store locations branches"
// Result: "what are store locations branches hours?"

