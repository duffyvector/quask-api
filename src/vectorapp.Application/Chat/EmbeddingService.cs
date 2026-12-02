using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.UI;
using Microsoft.Extensions.Configuration;
using vectorapp.Chat;
using vectorapp.Configuration;

namespace vectorapp.Application.Chat;

public interface IEmbeddingService : ITransientDependency
{
    /// <summary>
    /// Generates an embedding for the given text using configured AI provider.
    /// </summary>
    Task<float[]> GenerateEmbeddingAsync(string text);

    /// <summary>
    /// Calculates embeddings for a single knowledge chunk and updates it in the database.
    /// </summary>
    Task<KnowledgeChunk> CalculateAndSaveEmbeddingAsync(int knowledgeChunkId);

    /// <summary>
    /// Calculates embeddings for multiple knowledge chunks in batch.
    /// </summary>
    Task<int> CalculateEmbeddingsForChunksAsync(List<int> knowledgeChunkIds);

    /// <summary>
    /// Recalculates embeddings for chunks with stale embeddings.
    /// </summary>
    Task<int> RecalculateStaleEmbeddingsAsync(Guid datasetId);
}

public class EmbeddingService : vectorappAppServiceBase, IEmbeddingService
{
    private readonly IRepository<KnowledgeChunk> _knowledgeChunkRepository;
    private readonly IConfigurationRoot _appConfiguration;
    private readonly HttpClient _httpClient;
    private readonly IEmbeddingValidationService _embeddingValidationService;

    public EmbeddingService(
        IRepository<KnowledgeChunk> knowledgeChunkRepository,
        IAppConfigurationAccessor appConfigurationAccessor,
        IEmbeddingValidationService embeddingValidationService)
    {
        _knowledgeChunkRepository = knowledgeChunkRepository;
        _appConfiguration = appConfigurationAccessor.Configuration;
        _httpClient = new HttpClient();
        _embeddingValidationService = embeddingValidationService;
    }

    /// <summary>
    /// Generates an embedding for the given text.
    /// Supports OpenAI and Anthropic (mock for now) providers.
    /// </summary>
    public async Task<float[]> GenerateEmbeddingAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new UserFriendlyException("Text cannot be empty for embedding generation.");
        }

        var provider = _appConfiguration["Embedding:Provider"]?.ToLowerInvariant() ?? "openai";

        try
        {
            return provider switch
            {
                "openai" => await GenerateOpenAiEmbeddingAsync(text),
                "azure-openai" => await GenerateAzureOpenAiEmbeddingAsync(text),  // ← NEW
                "anthropic" => await GenerateAnthropicEmbeddingAsync(text),
                _ => throw new UserFriendlyException($"Unknown embedding provider: {provider}")
            };
        }
        catch (HttpRequestException ex)
        {
            Logger.Error($"HTTP error generating embedding: {ex.Message}", ex);
            throw new UserFriendlyException($"Failed to generate embedding: {ex.Message}");
        }
        catch (Exception ex)
        {
            Logger.Error($"Error generating embedding: {ex.Message}", ex);
            throw new UserFriendlyException($"Embedding generation failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Calculates embedding for a knowledge chunk and saves it to the database.
    /// Also updates the TextContentHash to mark the embedding as current.
    /// </summary>
    public async Task<KnowledgeChunk> CalculateAndSaveEmbeddingAsync(int knowledgeChunkId)
    {
        var knowledgeChunk = await _knowledgeChunkRepository.FirstOrDefaultAsync(knowledgeChunkId);
        if (knowledgeChunk == null)
        {
            throw new UserFriendlyException($"Knowledge chunk with ID {knowledgeChunkId} not found.");
        }

        try
        {
            Logger.Info($"Calculating embedding for knowledge chunk {knowledgeChunkId}...");

            // Generate embedding from chunk text
            var embedding = await GenerateEmbeddingAsync(knowledgeChunk.ChunkText);

            // Update the chunk with the embedding
            knowledgeChunk.EmbeddingVector = embedding;
            knowledgeChunk.LastIndexedAt = DateTime.UtcNow;

            // Mark embedding as current by updating the text hash
            _embeddingValidationService.MarkEmbeddingAsCurrent(knowledgeChunk);

            // Save to database
            await _knowledgeChunkRepository.UpdateAsync(knowledgeChunk);

            Logger.Info($"Successfully calculated and saved embedding for knowledge chunk {knowledgeChunkId}");
            return knowledgeChunk;
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to calculate embedding for chunk {knowledgeChunkId}: {ex.Message}", ex);
            throw;
        }
    }

    /// <summary>
    /// Calculates embeddings for multiple knowledge chunks in batch.
    /// </summary>
    public async Task<int> CalculateEmbeddingsForChunksAsync(List<int> knowledgeChunkIds)
    {
        if (knowledgeChunkIds == null || knowledgeChunkIds.Count == 0)
        {
            return 0;
        }

        var successCount = 0;
        var failureCount = 0;

        Logger.Info($"Starting batch embedding calculation for {knowledgeChunkIds.Count} chunks...");

        foreach (var chunkId in knowledgeChunkIds)
        {
            try
            {
                await CalculateAndSaveEmbeddingAsync(chunkId);
                successCount++;

                // Add a small delay between API calls to avoid rate limiting
                await Task.Delay(100);
            }
            catch (Exception ex)
            {
                Logger.Warn($"Failed to calculate embedding for chunk {chunkId}: {ex.Message}");
                failureCount++;
            }
        }

        Logger.Info($"Batch embedding calculation completed. Success: {successCount}, Failures: {failureCount}");

        return successCount;
    }

    /// <summary>
    /// Generates embedding using OpenAI's Embedding API.
    /// </summary>
    private async Task<float[]> GenerateOpenAiEmbeddingAsync(string text)
    {
        var apiKey = _appConfiguration["AI:OpenAI:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new UserFriendlyException("OpenAI API key is not configured.");
        }

        var model = _appConfiguration["Embedding:OpenAI:Model"] ?? "text-embedding-3-small";
        var endpointUrl = "https://api.openai.com/v1/embeddings";

        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

        var requestPayload = new
        {
            input = text,
            model = model
        };

        var response = await _httpClient.PostAsJsonAsync(endpointUrl, requestPayload);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            Logger.Error($"OpenAI Embedding API error: {response.StatusCode} - {responseContent}");
            throw new UserFriendlyException($"OpenAI API call failed: {response.StatusCode}");
        }

        try
        {
            var result = JsonSerializer.Deserialize<OpenAiEmbeddingResponse>(responseContent);
            if (result?.Data == null || result.Data.Count == 0)
            {
                throw new UserFriendlyException("No embedding data returned from OpenAI.");
            }

            // Convert List<float> to float[]
            return result.Data[0].Embedding.ToArray();
        }
        catch (JsonException ex)
        {
            Logger.Error($"Failed to parse OpenAI response: {ex.Message}");
            throw new UserFriendlyException("Failed to parse embedding response.");
        }
    }

    /// <summary>
    /// Generates embedding using Azure OpenAI's Embedding API.
    /// </summary>
    private async Task<float[]> GenerateAzureOpenAiEmbeddingAsync(string text)
    {
        var apiKey = _appConfiguration["AI:AzureOpenAI:ApiKey"];
        var endpoint = _appConfiguration["AI:AzureOpenAI:Endpoint"]?.TrimEnd('/');
        var deploymentName = _appConfiguration["AI:AzureOpenAI:DeploymentName"] ?? "text-embedding-ada-002";

        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(endpoint))
        {
            throw new UserFriendlyException("Azure OpenAI API key and endpoint must be configured.");
        }

        var url = $"{endpoint}/openai/deployments/{deploymentName}/embeddings?api-version=2023-05-15";

        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
        _httpClient.DefaultRequestHeaders.Add("OpenAI-Organization", _appConfiguration["AI:OpenAI:Organization"]);

        var requestPayload = new
        {
            input = text,
            model = deploymentName
        };

        var response = await _httpClient.PostAsJsonAsync(url, requestPayload);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            Logger.Error($"Azure OpenAI Embedding API error: {response.StatusCode} - {responseContent}");
            throw new UserFriendlyException($"Azure OpenAI API call failed: {response.StatusCode}");
        }

        try
        {
            var result = JsonSerializer.Deserialize<OpenAiEmbeddingResponse>(responseContent);
            if (result?.Data == null || result.Data.Count == 0)
            {
                throw new UserFriendlyException("No embedding data returned from Azure OpenAI.");
            }

            // Convert List<float> to float[]
            return result.Data[0].Embedding.ToArray();
        }
        catch (JsonException ex)
        {
            Logger.Error($"Failed to parse Azure OpenAI response: {ex.Message}");
            throw new UserFriendlyException("Failed to parse embedding response.");
        }
    }

    /// <summary>
    /// Generates embedding using Anthropic's API (uses Claude for text understanding).
    /// Note: Anthropic doesn't have a dedicated embedding API, so this returns a mock/placeholder.
    /// In production, you'd want to use a dedicated service or fallback to OpenAI.
    /// </summary>
    private async Task<float[]> GenerateAnthropicEmbeddingAsync(string text)
    {
        // Anthropic doesn't provide embeddings yet, so we use a placeholder strategy
        // Option 1: Use OpenAI as fallback (recommended)
        var fallbackToOpenAi = _appConfiguration["Embedding:Anthropic:FallbackToOpenAI"] ?? "true";
        if (fallbackToOpenAi.Equals("true", StringComparison.OrdinalIgnoreCase))
        {
            return await GenerateOpenAiEmbeddingAsync(text);
        }

        // Option 2: Return mock embedding (for demo/testing only)
        Logger.Warn("Anthropic embedding not implemented, returning mock embedding.");
        return GenerateMockEmbedding(text);
    }

    /// <summary>
    /// Generates a mock embedding based on text hash (for testing/demo only).
    /// DO NOT use in production.
    /// </summary>
    private float[] GenerateMockEmbedding(string text)
    {
        // Create a deterministic but pseudo-random embedding based on text
        var embedding = new float[1536]; // Match OpenAI embedding dimension
        var hash = text.GetHashCode();
        var random = new Random(hash);

        for (int i = 0; i < embedding.Length; i++)
        {
            embedding[i] = (float)(random.NextDouble() - 0.5f);
        }

        // Normalize the vector
        return NormalizeVector(embedding);
    }

    /// <summary>
    /// Normalizes a vector to unit length.
    /// </summary>
    private float[] NormalizeVector(float[] vector)
    {
        float magnitude = 0;
        foreach (var value in vector)
        {
            magnitude += value * value;
        }
        magnitude = (float)Math.Sqrt(magnitude);

        if (magnitude == 0)
        {
            return vector;
        }

        var normalized = new float[vector.Length];
        for (int i = 0; i < vector.Length; i++)
        {
            normalized[i] = vector[i] / magnitude;
        }

        return normalized;
    }

    /// <summary>
    /// Recalculates embeddings for all chunks with stale embeddings in a dataset.
    /// A chunk's embedding is considered stale if the text has changed since the embedding was calculated.
    /// </summary>
    public async Task<int> RecalculateStaleEmbeddingsAsync(Guid datasetId)
    {
        if (datasetId == Guid.Empty)
            throw new UserFriendlyException("Dataset ID is required.");

        try
        {
            Logger.Info($"Finding chunks with stale embeddings in dataset {datasetId}...");

            // Get all chunks with stale embeddings
            var staleChunks = await _embeddingValidationService.GetChunksWithStaleEmbeddingsAsync(datasetId);

            if (staleChunks.Count == 0)
            {
                Logger.Info($"No stale embeddings found in dataset {datasetId}");
                return 0;
            }

            Logger.Info($"Found {staleChunks.Count} chunks with stale embeddings. Starting recalculation...");

            var successCount = 0;
            var failureCount = 0;

            foreach (var chunk in staleChunks)
            {
                try
                {
                    // Generate new embedding
                    var embedding = await GenerateEmbeddingAsync(chunk.ChunkText);

                    // Update chunk
                    chunk.EmbeddingVector = embedding;
                    chunk.LastIndexedAt = DateTime.UtcNow;

                    // Mark embedding as current
                    _embeddingValidationService.MarkEmbeddingAsCurrent(chunk);

                    await _knowledgeChunkRepository.UpdateAsync(chunk);
                    successCount++;

                    Logger.Debug($"Recalculated embedding for stale chunk {chunk.Id}");

                    // Add delay to avoid rate limiting
                    await Task.Delay(100);
                }
                catch (Exception ex)
                {
                    failureCount++;
                    Logger.Warn($"Failed to recalculate embedding for chunk {chunk.Id}: {ex.Message}");
                }
            }

            var message = $"Stale embedding recalculation completed. " +
                         $"Total: {staleChunks.Count}, Successful: {successCount}, Failed: {failureCount}";
            Logger.Info(message);

            return successCount;
        }
        catch (Exception ex)
        {
            Logger.Error($"Error recalculating stale embeddings for dataset {datasetId}: {ex.Message}", ex);
            throw;
        }
    }
}

/// <summary>
/// Response models for embedding APIs.
/// </summary>
public class OpenAiEmbeddingResponse
{
    [JsonPropertyName("object")]
    public string Object { get; set; }

    [JsonPropertyName("data")]
    public List<OpenAiEmbeddingData> Data { get; set; }

    [JsonPropertyName("model")]
    public string Model { get; set; }

    [JsonPropertyName("usage")]
    public OpenAiUsage Usage { get; set; }
}

public class OpenAiEmbeddingData
{
    [JsonPropertyName("object")]
    public string Object { get; set; }

    [JsonPropertyName("embedding")]
    public List<float> Embedding { get; set; }

    [JsonPropertyName("index")]
    public int Index { get; set; }
}

public class OpenAiUsage
{
    [JsonPropertyName("prompt_tokens")]
    public int PromptTokens { get; set; }

    [JsonPropertyName("total_tokens")]
    public int TotalTokens { get; set; }
}

