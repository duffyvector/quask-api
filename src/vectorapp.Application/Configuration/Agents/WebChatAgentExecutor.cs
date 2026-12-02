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
using vectorapp.Chat;
using vectorapp.Chat.Dtos;
using vectorapp.Configuration.Dtos;
using vectorapp.Scheduling;
using vectorapp.Scheduling.Dtos;
using vectorapp.Storage;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// WebChat Agent Executor - Provides conversational AI for knowledge base interactions with RAG.
/// Uses vector search to find relevant knowledge chunks and includes them as context for intelligent responses.
/// </summary>
public class WebChatAgentExecutor : vectorappAppServiceBase, IAgentExecutor, ITransientDependency
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IKnowledgeChunksAppService _knowledgeChunksAppService;
    private readonly IConfigurationRoot _appConfiguration;
    private readonly IAppointmentLocationService _appointmentLocationService;
    private readonly IWebChatConfigurationManager _configManager;

    public WebChatAgentExecutor(
        IRepository<Dataset, Guid> datasetRepository,
        IKnowledgeChunksAppService knowledgeChunksAppService,
        IAppConfigurationAccessor appConfigurationAccessor,
        IAppointmentLocationService appointmentLocationService,
        IWebChatConfigurationManager configManager)
    {
        _datasetRepository = datasetRepository;
        _knowledgeChunksAppService = knowledgeChunksAppService;
        _appConfiguration = appConfigurationAccessor.Configuration;
        _appointmentLocationService = appointmentLocationService;
        _configManager = configManager;
    }

    public bool CanExecute(string agentType)
    {
        // V1 is deprecated for routing. WebChatAgentExecutorV2 owns WebChat execution
        // (Agent Logic + Agent Topics / GuidedFlow + RAG fallback).
        return false;
    }

    /// <summary>
    /// Executes the agent. The chatSessionId and images parameters are ignored in this implementation.
    /// </summary>
    public async Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt, Guid? chatSessionId = null, List<ImageInputDto> images = null)
    {
        try
        {
            // Parse metadata-driven configuration from Dataset
            var config = _configManager.ParseConfiguration(dataset.AgentConfiguration);

            Logger.Info($"Starting WebChat agent execution for dataset '{dataset.Name}'. " +
                $"Agent Identity: {config.AgentIdentity}. " +
                $"Appointment Scheduling: {config.EnableAppointmentScheduling}");

            // STEP 1: Check if appointment scheduling is enabled and query matches configured keywords
            if (config.EnableAppointmentScheduling)
            {
                var appointmentKeywords = _configManager.GetAppointmentKeywords(config);
                if (IsMatchingQuery(userPrompt, appointmentKeywords))
                {
                    Logger.Info("Detected appointment scheduling query based on configured keywords.");
                    return await HandleAppointmentSchedulingAsync(userPrompt);
                }
            }

            // STEP 2: Use metadata-driven RAG-based knowledge search
            Logger.Info("Step 1: Searching knowledge base for relevant context...");
            var expansions = _configManager.GetQueryExpansions(config);
            var similarChunks = await SearchKnowledgeAsync(
                dataset.Id,
                userPrompt,
                config.TopK,
                config.SimilarityThreshold,
                expansions);

            Logger.Info($"Step 2: Found {similarChunks.Count} relevant chunks. Building RAG context...");

            // Step 3: Build RAG context using configured formatting
            var ragContext = BuildRagContext(similarChunks, config);

            // Step 4: Build augmented prompt using configured template and agent identity
            var augmentedPrompt = BuildAugmentedPrompt(dataset, userPrompt, ragContext, config);

            // Step 5: Call Claude API with augmented prompt
            Logger.Info("Step 3: Calling Claude AI with augmented prompt...");
            var aiResponse = await CallClaudeAsync(augmentedPrompt);

            if (string.IsNullOrWhiteSpace(aiResponse))
            {
                throw new UserFriendlyException("AI returned empty response.");
            }

            Logger.Info("WebChat agent execution completed successfully.");

            // Build source references if configured
            var sourceReferences = config.IncludeSourceReferences
                ? BuildSourceReferences(similarChunks)
                : new List<SourceReferenceDto>();

            // Enhance response with source links call-to-action
            var enhancedResponse = EnhanceResponseWithSourceLinks(aiResponse, sourceReferences);

            // Use configured follow-up questions or defaults
            var followUpQuestions = config.SuggestedFollowUpQuestions.Count > 0
                ? config.SuggestedFollowUpQuestions
                : GetDefaultFollowUpQuestions();

            return new WebChatAgentResponseDto
            {
                Success = true,
                MessageText = enhancedResponse,
                UserPrompt = userPrompt,
                HasData = similarChunks.Count > 0,
                SourceReferences = sourceReferences,
                SuggestedFollowUps = followUpQuestions
            };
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
    /// Metadata-driven query matching using configured keywords from Dataset.AgentConfiguration
    /// No hard-coded keywords - all configuration comes from the Database
    /// </summary>
    private bool IsMatchingQuery(string userPrompt, List<string> keywords)
    {
        if (keywords == null || keywords.Count == 0)
            return false;

        var promptLower = userPrompt.ToLower().Trim();
        return keywords.Any(keyword => promptLower.Contains(keyword.ToLower()));
    }

    /// <summary>
    /// Returns default follow-up questions when configuration doesn't specify any
    /// Global defaults only
    /// </summary>
    private List<string> GetDefaultFollowUpQuestions()
    {
        return new List<string>
        {
            "Tell me more about this",
            "How does this apply to my data?",
            "What are the next steps?"
        };
    }

    /// <summary>
    /// Handles appointment scheduling queries by routing to the appointment location service.
    /// Guides the user through postal code ? county ? store selection.
    /// </summary>
    private async Task<AgentResponseDto> HandleAppointmentSchedulingAsync(string userPrompt)
    {
        try
        {
            Logger.Info("Handling appointment scheduling request...");

            // Get all available postal codes
            var postalCodes = await _appointmentLocationService.GetPostalCodesAsync();

            if (postalCodes == null || postalCodes.Count == 0)
            {
                return CreateAppointmentResponse(
                    false,
                    "I'm sorry, but we don't currently have any locations available for scheduling appointments. " +
                    "Please contact our main office directly for more information.",
                    userPrompt);
            }

            // Build response that asks for postal code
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
            // Step 1: Ask for postal code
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
                    response.AppendLine($"• **{pc.Code}** - {pc.Description}");
                }
                response.AppendLine();
                response.AppendLine("Please let me know which postal code you'd like to schedule in, and I'll show you the available counties.");
            }
        }
        else if (stores == null)
        {
            // Step 2: Ask for county selection (if multiple)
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
                    response.AppendLine($"• **{county.Name}**");
                }
                response.AppendLine();
                response.AppendLine("Which county would you prefer?");
            }
        }
        else
        {
            // Step 3: Show store options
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
    /// Metadata-driven knowledge search using configured TopK and SimilarityThreshold from Dataset
    /// All parameters come from Dataset.AgentConfiguration, not hard-coded
    /// </summary>
    private async Task<List<KnowledgeChunkDto>> SearchKnowledgeAsync(
        Guid datasetId,
        string searchText,
        int topK,
        float similarityThreshold,
        Dictionary<string, string> expansions)
    {
        try
        {
            // Expand query using metadata-configured expansions
            var expandedSearchText = ExpandQueryUsingMetadata(searchText, expansions);

            var input = new FindSimilarChunksInput
            {
                SearchText = expandedSearchText,
                DatasetId = datasetId,
                TopK = topK,  // From configuration
                SimilarityThreshold = similarityThreshold  // From configuration
            };

            var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(input);

            if (results.Count == 0)
            {
                Logger.Info($"No results found for query: '{searchText}' (expanded: '{expandedSearchText}')");
            }
            else
            {
                Logger.Info($"Found {results.Count} results for query: '{searchText}' (expanded: '{expandedSearchText}')");
            }

            return results ?? new List<KnowledgeChunkDto>();
        }
        catch (Exception ex)
        {
            Logger.Warn($"Vector search failed: {ex.Message}. Continuing without knowledge context.");
            return new List<KnowledgeChunkDto>();
        }
    }

    /// <summary>
    /// Metadata-driven query expansion using configured mappings from Dataset.AgentConfiguration
    /// No hard-coded expansions - all come from the Database configuration
    /// </summary>
    private string ExpandQueryUsingMetadata(string query, Dictionary<string, string> expansions)
    {
        if (string.IsNullOrWhiteSpace(query) || expansions == null || expansions.Count == 0)
            return query;

        var queryLower = query.ToLower().Trim();

        // Apply metadata-configured expansions
        foreach (var expansion in expansions)
        {
            if (queryLower.Contains(expansion.Key.ToLower()))
            {
                queryLower = queryLower.Replace(expansion.Key.ToLower(), expansion.Value);
            }
        }

        return queryLower;
    }

    /// <summary>
    /// Metadata-driven RAG context building using configured headers/footers from Dataset
    /// All formatting comes from configuration, not hard-coded
    /// </summary>
    private string BuildRagContext(List<KnowledgeChunkDto> chunks, WebChatAgentConfiguration config)
    {
        if (chunks == null || chunks.Count == 0)
        {
            return string.Empty;
        }

        var contextBuilder = new System.Text.StringBuilder();
        contextBuilder.AppendLine(config.RagContextHeaderFormat);
        contextBuilder.AppendLine();

        for (int i = 0; i < chunks.Count; i++)
        {
            contextBuilder.AppendLine($"[Reference {i + 1}] {chunks[i].ChunkText}");
            contextBuilder.AppendLine();
        }

        contextBuilder.AppendLine(config.RagContextFooterFormat);

        return contextBuilder.ToString();
    }

    /// <summary>
    /// Builds source references from knowledge chunks for transparency and verification.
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
                // Note: SimilarityScore would need to be returned from FindSimilarChunksAsync
                // For now, we rely on chunks being sorted by relevance (highest first)
            });
        }

        return references;
    }

    /// <summary>
    /// Enhances the AI response with call-to-action links to source URLs.
    /// Adds helpful text directing users to learn more from the original sources.
    /// </summary>
    private string EnhanceResponseWithSourceLinks(string aiResponse, List<SourceReferenceDto> sourceReferences)
    {
        if (sourceReferences == null || sourceReferences.Count == 0)
            return aiResponse;

        // Collect unique URL sources
        var urlSources = sourceReferences
            .Where(s => !string.IsNullOrEmpty(s.Source) && s.Source.StartsWith("http"))
            .DistinctBy(s => s.Source)
            .ToList();

        if (urlSources.Count == 0)
            return aiResponse;

        // Build call-to-action section with links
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
            callToAction.AppendLine($"• [{linkText}]({source.Source})");
        }

        // Append call-to-action to response
        return aiResponse + callToAction.ToString();
    }

    /// <summary>
    /// Extracts a human-readable title from the source URL or identifier.
    /// </summary>
    private string ExtractSourceTitle(string source, object sourceType)
    {
        if (string.IsNullOrEmpty(source))
            return "Unknown Source";

        // For URLs: extract page title from URL
        if (source.StartsWith("http"))
        {
            try
            {
                var uri = new Uri(source);
                var pathSegments = uri.AbsolutePath.TrimEnd('/').Split('/');
                var lastSegment = pathSegments[pathSegments.Length - 1];

                if (!string.IsNullOrEmpty(lastSegment) && lastSegment != "index.html")
                {
                    // Convert URL-friendly names to readable text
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

        // For manual entries or FAQ
        return source == "Manual Entry" ? "Manually Added" : source;
    }

    /// <summary>
    /// Metadata-driven augmented prompt building using configured template and agent identity
    /// Entire prompt structure comes from Dataset.AgentConfiguration
    /// </summary>
    private string BuildAugmentedPrompt(
        Dataset dataset,
        string userPrompt,
        string ragContext,
        WebChatAgentConfiguration config)
    {
        // Get agent identity context from configuration
        var agentContext = _configManager.GetAgentIdentityContext(config);

        // Build instructions using configured conversation style
        var instructions = $"Please provide a helpful and accurate response in a {config.ConversationStyle} tone based on the knowledge base context provided above.";

        // Use configured prompt template or default
        var promptTemplate = !string.IsNullOrWhiteSpace(config.PromptTemplate)
            ? config.PromptTemplate
            : BuildDefaultPromptTemplate();

        // Substitute placeholders
        var prompt = promptTemplate
            .Replace("{SystemPrompt}", dataset.SystemPrompt ?? string.Empty)
            .Replace("{AgentContext}", agentContext)
            .Replace("{KnowledgeBase}", ragContext)
            .Replace("{UserPrompt}", userPrompt)
            .Replace("{Instructions}", instructions);

        return prompt.Trim();
    }

    /// <summary>
    /// Default prompt template when not configured in Dataset
    /// Used as fallback for backward compatibility
    /// </summary>
    private string BuildDefaultPromptTemplate()
    {
        return @"{SystemPrompt}

{AgentContext}

{KnowledgeBase}

USER QUESTION:
{UserPrompt}

{Instructions}";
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

