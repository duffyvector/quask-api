# WebChat Agent Metadata-Driven Architecture
## Making WebChatAgentExecutor Fully Configurable via Dataset

## Overview

This guide shows how to refactor `WebChatAgentExecutor` to be completely metadata-driven, with all logic/rules stored in the `Dataset` entity instead of hard-coded in the executor.

### Current State
```
WebChatAgentExecutor (Hard-coded logic)
??? IsAppointmentSchedulingQuery() [Hard-coded keywords]
??? ExpandQuery() [Hard-coded mappings]
??? BuildRagContext() [Hard-coded formatting]
??? BuildAugmentedPrompt() [Hard-coded structure]
```

### Target State
```
WebChatAgentExecutor (Generic executor)
??? Reads from Dataset.AgentConfiguration
??? Reads from Dataset.SystemPrompt (Agent Identity)
??? Reads from Dataset.AgentLogic (Declarative rules)
??? Executes based on metadata
```

---

## Step 1: Extend WebChatAgentConfiguration

Create a comprehensive configuration that holds all the logic rules.

```csharp
// src/vectorapp.Core/Configuration/AgentConfigurations.cs

public class WebChatAgentConfiguration : AgentConfigurationBase
{
    public WebChatAgentConfiguration()
    {
        AgentType = AgentTypeConsts.WebChat;
        Temperature = 0.8;
    }

    // RAG Configuration
    public int TopK { get; set; } = 5;
    public float SimilarityThreshold { get; set; } = 0.5f;

    // Query Expansion Rules
    public Dictionary<string, string> QueryExpansions { get; set; } = new();

    // Appointment Scheduling Configuration
    public bool EnableAppointmentScheduling { get; set; } = false;
    public List<string> AppointmentKeywords { get; set; } = new();
    public string AppointmentPromptTemplate { get; set; } = "default";

    // Agent Context
    public string AgentIdentity { get; set; }  // Company name, role
    public string ConversationStyle { get; set; } = "Professional"; // Professional, Friendly, Technical
    public int ConversationMemoryLimit { get; set; } = 10;
    public List<string> SuggestedFollowUpQuestions { get; set; } = new();

    // RAG Context Formatting
    public string RagContextHeaderFormat { get; set; } = "=== COMPANY KNOWLEDGE BASE ===";
    public string RagContextFooterFormat { get; set; } = "=== END KNOWLEDGE BASE ===";
    public bool IncludeSourceReferences { get; set; } = true;

    // Augmented Prompt Configuration
    public bool IncludeAgentIdentityContext { get; set; } = true;
    public string PromptTemplate { get; set; } = @"
{SystemPrompt}

{AgentContext}

{KnowledgeBase}

USER QUESTION:
{UserPrompt}

{Instructions}";
}
```

---

## Step 2: Create a Configuration Manager

Create a service to parse and manage the configuration:

```csharp
// src/vectorapp.Application/Configuration/Agents/WebChatConfigurationManager.cs

using System.Collections.Generic;
using System.Text.Json;
using Abp.Dependency;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Agents;

public interface IWebChatConfigurationManager : ITransientDependency
{
    WebChatAgentConfiguration ParseConfiguration(string agentConfigurationJson);
    T GetConfigurationValue<T>(Dataset dataset, string key, T defaultValue = default);
}

public class WebChatConfigurationManager : IWebChatConfigurationManager
{
    public WebChatAgentConfiguration ParseConfiguration(string agentConfigurationJson)
    {
        if (string.IsNullOrWhiteSpace(agentConfigurationJson))
        {
            return new WebChatAgentConfiguration(); // Return defaults
        }

        try
        {
            return JsonSerializer.Deserialize<WebChatAgentConfiguration>(
                agentConfigurationJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
            ) ?? new WebChatAgentConfiguration();
        }
        catch
        {
            return new WebChatAgentConfiguration(); // Fallback to defaults
        }
    }

    public T GetConfigurationValue<T>(Dataset dataset, string key, T defaultValue = default)
    {
        if (string.IsNullOrWhiteSpace(dataset?.AgentConfiguration))
            return defaultValue;

        try
        {
            using var doc = JsonDocument.Parse(dataset.AgentConfiguration);
            if (doc.RootElement.TryGetProperty(key, out var element))
            {
                return JsonSerializer.Deserialize<T>(element.GetRawText()) ?? defaultValue;
            }
        }
        catch { }

        return defaultValue;
    }
}
```

---

## Step 3: Refactor WebChatAgentExecutor

Make it metadata-driven:

```csharp
// src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutor.cs

public class WebChatAgentExecutor : vectorappAppServiceBase, IAgentExecutor, ITransientDependency
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IKnowledgeChunksAppService _knowledgeChunksAppService;
    private readonly IConfigurationRoot _appConfiguration;
    private readonly IAppointmentLocationService _appointmentLocationService;
    private readonly IWebChatConfigurationManager _configManager; // NEW

    public WebChatAgentExecutor(
        IRepository<Dataset, Guid> datasetRepository,
        IKnowledgeChunksAppService knowledgeChunksAppService,
        IAppConfigurationAccessor appConfigurationAccessor,
        IAppointmentLocationService appointmentLocationService,
        IWebChatConfigurationManager configManager) // NEW
    {
        _datasetRepository = datasetRepository;
        _knowledgeChunksAppService = knowledgeChunksAppService;
        _appConfiguration = appConfigurationAccessor.Configuration;
        _appointmentLocationService = appointmentLocationService;
        _configManager = configManager;
    }

    public async Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt)
    {
        try
        {
            // Parse configuration from Dataset
            var config = _configManager.ParseConfiguration(dataset.AgentConfiguration);

            Logger.Info($"Starting WebChat agent execution for dataset '{dataset.Name}' with config: {config.AgentIdentity}");

            // STEP 1: Check if appointment scheduling is enabled and query matches
            if (config.EnableAppointmentScheduling && 
                IsMatchingQuery(userPrompt, config.AppointmentKeywords))
            {
                Logger.Info("Detected appointment scheduling query based on configuration keywords.");
                return await HandleAppointmentSchedulingAsync(userPrompt);
            }

            // STEP 2: Use metadata-driven RAG search
            Logger.Info("Step 1: Searching knowledge base...");
            var similarChunks = await SearchKnowledgeAsync(
                dataset.Id, 
                userPrompt, 
                config.TopK,
                config.SimilarityThreshold,
                config.QueryExpansions); // Pass expansions

            Logger.Info($"Step 2: Found {similarChunks.Count} chunks. Building context...");

            var ragContext = BuildRagContext(similarChunks, config);
            var augmentedPrompt = BuildAugmentedPrompt(dataset, userPrompt, ragContext, config);

            Logger.Info("Step 3: Calling AI...");
            var aiResponse = await CallClaudeAsync(augmentedPrompt);

            if (string.IsNullOrWhiteSpace(aiResponse))
                throw new UserFriendlyException("AI returned empty response.");

            var sourceReferences = config.IncludeSourceReferences 
                ? BuildSourceReferences(similarChunks) 
                : new List<SourceReferenceDto>();

            var enhancedResponse = EnhanceResponseWithSourceLinks(aiResponse, sourceReferences);

            return new WebChatAgentResponseDto
            {
                Success = true,
                MessageText = enhancedResponse,
                UserPrompt = userPrompt,
                HasData = similarChunks.Count > 0,
                SourceReferences = sourceReferences,
                SuggestedFollowUps = config.SuggestedFollowUpQuestions.Count > 0 
                    ? config.SuggestedFollowUpQuestions 
                    : GetDefaultFollowUps()
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"WebChat Agent failed: {ex.Message}", ex);
            return CreateErrorResponse(userPrompt, ex);
        }
    }

    /// <summary>
    /// Metadata-driven query matching using configured keywords
    /// </summary>
    private bool IsMatchingQuery(string userPrompt, List<string> keywords)
    {
        if (keywords == null || keywords.Count == 0)
            return false;

        var promptLower = userPrompt.ToLower().Trim();
        return keywords.Any(keyword => promptLower.Contains(keyword.ToLower()));
    }

    /// <summary>
    /// Metadata-driven knowledge search
    /// </summary>
    private async Task<List<KnowledgeChunkDto>> SearchKnowledgeAsync(
        Guid datasetId, 
        string searchText,
        int topK,
        float threshold,
        Dictionary<string, string> expansions)
    {
        try
        {
            var expandedSearchText = ExpandQueryUsingMetadata(searchText, expansions);

            var input = new FindSimilarChunksInput
            {
                SearchText = expandedSearchText,
                DatasetId = datasetId,
                TopK = topK,
                SimilarityThreshold = threshold
            };

            var results = await _knowledgeChunksAppService.FindSimilarChunksAsync(input);
            
            Logger.Info($"Found {results.Count} results for '{searchText}' (expanded: '{expandedSearchText}')");
            return results ?? new List<KnowledgeChunkDto>();
        }
        catch (Exception ex)
        {
            Logger.Warn($"Vector search failed: {ex.Message}. Continuing without context.");
            return new List<KnowledgeChunkDto>();
        }
    }

    /// <summary>
    /// Metadata-driven query expansion using configured mappings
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
    /// Metadata-driven RAG context building
    /// </summary>
    private string BuildRagContext(List<KnowledgeChunkDto> chunks, WebChatAgentConfiguration config)
    {
        if (chunks == null || chunks.Count == 0)
            return string.Empty;

        var builder = new System.Text.StringBuilder();
        builder.AppendLine(config.RagContextHeaderFormat);
        builder.AppendLine();

        for (int i = 0; i < chunks.Count; i++)
        {
            builder.AppendLine($"[Reference {i + 1}] {chunks[i].ChunkText}");
            builder.AppendLine();
        }

        builder.AppendLine(config.RagContextFooterFormat);
        return builder.ToString();
    }

    /// <summary>
    /// Metadata-driven augmented prompt building
    /// </summary>
    private string BuildAugmentedPrompt(
        Dataset dataset, 
        string userPrompt, 
        string ragContext,
        WebChatAgentConfiguration config)
    {
        var agentContext = config.IncludeAgentIdentityContext 
            ? BuildAgentIdentityContext(config) 
            : string.Empty;

        var instructions = $"Please provide a helpful and accurate response based on the knowledge base context. Use the {config.ConversationStyle} tone.";

        var prompt = config.PromptTemplate
            .Replace("{SystemPrompt}", dataset.SystemPrompt ?? string.Empty)
            .Replace("{AgentContext}", agentContext)
            .Replace("{KnowledgeBase}", ragContext)
            .Replace("{UserPrompt}", userPrompt)
            .Replace("{Instructions}", instructions);

        return prompt.Trim();
    }

    /// <summary>
    /// Builds agent identity context from configuration
    /// </summary>
    private string BuildAgentIdentityContext(WebChatAgentConfiguration config)
    {
        if (string.IsNullOrWhiteSpace(config.AgentIdentity))
            return string.Empty;

        var builder = new System.Text.StringBuilder();
        builder.AppendLine("=== AGENT IDENTITY ===");
        builder.AppendLine(config.AgentIdentity);
        builder.AppendLine("=== END AGENT IDENTITY ===");
        return builder.ToString();
    }

    // ... rest of methods remain similar but use config parameters
}
```

---

## Step 4: Example Dataset Configuration

Create a JSON configuration to store in `Dataset.AgentConfiguration`:

```json
{
  "agentType": "WebChat",
  "maxTokens": 2048,
  "temperature": 0.8,
  "topK": 5,
  "similarityThreshold": 0.5,
  "conversationStyle": "Professional",
  "agentIdentity": "You are a customer service representative for Window World of Massachusetts, a premium window and door replacement company.",
  "enableAppointmentScheduling": true,
  "appointmentKeywords": [
    "schedule",
    "appointment",
    "book",
    "reserve",
    "availability",
    "meeting",
    "consultation"
  ],
  "queryExpansions": {
    "your showroom": "showroom locations store",
    "your location": "store locations branches",
    "your service": "service locations coverage area",
    "where are you": "location store address contact",
    "windows": "replacement windows vinyl wood fiberglass options",
    "doors": "replacement doors entry patio sliding"
  },
  "ragContextHeaderFormat": "=== COMPANY KNOWLEDGE BASE ===",
  "ragContextFooterFormat": "=== END KNOWLEDGE BASE ===",
  "includeSourceReferences": true,
  "includeAgentIdentityContext": true,
  "conversationMemoryLimit": 10,
  "suggestedFollowUpQuestions": [
    "Tell me more about this",
    "What are the next steps?",
    "How does this apply to me?"
  ],
  "promptTemplate": "{SystemPrompt}\n\n{AgentContext}\n\n{KnowledgeBase}\n\nUSER QUESTION:\n{UserPrompt}\n\n{Instructions}"
}
```

---

## Step 5: Update DTOs

Add `AgentLogic` and enhanced `AgentConfiguration` to DTOs:

```csharp
// src/vectorapp.Application.Shared/Configuration/Dtos/CreateOrEditDatasetDto.cs

public class CreateOrEditDatasetDto : EntityDto<Guid?>
{
    [Required]
    [StringLength(DatasetConsts.MaxNameLength, MinimumLength = DatasetConsts.MinNameLength)]
    public string Name { get; set; }

    [Required]
    public string SystemPrompt { get; set; }

    public string ConnectionString { get; set; }

    [Required]
    [StringLength(DatasetConsts.MaxConnectionTypeLength, MinimumLength = DatasetConsts.MinConnectionTypeLength)]
    public string ConnectionType { get; set; }

    [Required]
    [StringLength(DatasetConsts.MaxConnectionTypeLength, MinimumLength = DatasetConsts.MinConnectionTypeLength)]
    public string AIEndPoint { get; set; }

    [Required]
    [StringLength(50)]
    public string AgentType { get; set; } = "SqlQuery";

    /// <summary>
    /// JSON configuration for the agent (holds all logic/rules as metadata)
    /// </summary>
    public string AgentConfiguration { get; set; }

    public string OutputTemplate { get; set; }

    public string PromptHints { get; set; }

    /// <summary>
    /// Declarative logic rules for routing/branching (if using logic engine)
    /// </summary>
    public string AgentLogic { get; set; }
}
```

---

## Benefits of This Approach

| Aspect | Before | After |
|--------|--------|-------|
| **Maintenance** | Hard-coded changes require recompile | Change JSON, redeploy data |
| **Multi-tenancy** | Same logic for all | Each dataset can have unique config |
| **Scalability** | Limited customization | Unlimited configuration options |
| **Testing** | Hard to test variations | Easy to test with different configs |
| **Non-devs** | Can't modify logic | Can manage JSON configurations |
| **Reusability** | One size fits all | Reusable patterns for different clients |

---

## Deployment Workflow

1. **Create migration** to ensure `Dataset.AgentConfiguration` column exists
2. **Seed default configurations** for existing datasets
3. **Update UI** to allow editing JSON configurations
4. **Deploy code** with new metadata-driven executor
5. **Test** with provided configuration examples

---

## Example Usage in Admin UI

```json
{
  "name": "WindowWorld - MA Chat",
  "agentType": "WebChat",
  "systemPrompt": "You are a helpful customer service bot for Window World of Massachusetts...",
  "agentConfiguration": {
    "agentIdentity": "Customer service representative for Window World",
    "enableAppointmentScheduling": true,
    "conversationStyle": "Friendly",
    "queryExpansions": {
      "your showroom": "showroom locations"
    }
  }
}
```

---

## Next Steps

1. Implement `IWebChatConfigurationManager`
2. Update `WebChatAgentExecutor` to use configuration
3. Register services in DI container
4. Create migration for any schema changes
5. Seed default configurations
6. Update UI to allow JSON editing
7. Test thoroughly with various configurations

