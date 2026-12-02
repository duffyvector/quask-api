using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Runtime.Caching;

namespace vectorapp.Configuration.Caching;

/// <summary>
/// Generic cache manager for any agent type
/// Works with image-based agents (ImageEdit, ImageGeneration, etc.)
/// Supports both simple text and binary data inputs
/// </summary>
public interface IGenericAgentCacheManager : ITransientDependency
{
    /// <summary>
    /// Get cached result for agent operation
    /// </summary>
    Task<GenericAgentCacheItem> GetCachedResultAsync(string cacheKey);

    /// <summary>
    /// Generate deterministic cache key from inputs
    /// Supports multiple input types: binary data, text, numbers
    /// </summary>
    string GenerateCacheKey(string agentType, params object[] inputs);

    /// <summary>
    /// Cache result from agent operation
    /// </summary>
    Task<string> SetCachedResultAsync(
        string agentType,
        GenericAgentCacheItem result,
        params object[] inputs);

    /// <summary>
    /// Clear all cache for specific agent type
    /// </summary>
    Task ClearCacheByAgentAsync(string agentType);

    /// <summary>
    /// Get cache statistics
    /// </summary>
    Task<AgentCacheStatistics> GetStatisticsAsync(string agentType);
}

public class GenericAgentCacheManager : IGenericAgentCacheManager
{
    private const string CacheNameTemplate = "AgentCache_{0}";

    private readonly ICacheManager _cacheManager;

    public GenericAgentCacheManager(ICacheManager cacheManager)
    {
        _cacheManager = cacheManager;
    }

    public async Task<GenericAgentCacheItem> GetCachedResultAsync(string cacheKey)
    {
        if (string.IsNullOrWhiteSpace(cacheKey))
            return null;

        try
        {
            // Extract agent type from cache key format: "agentType_hash"
            var parts = cacheKey.Split('_', 2);
            if (parts.Length < 2)
                return null;

            var agentType = parts[0];
            var cache = _cacheManager.GetCache<string, GenericAgentCacheItem>(
                string.Format(CacheNameTemplate, agentType));

            var result = await cache.GetOrDefaultAsync(cacheKey);

            if (result != null)
            {
                // Track hit
                await UpdateStatisticsAsync(agentType, isHit: true);
            }

            return result;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Cache retrieval failed: {ex.Message}");
            return null;
        }
    }

    public string GenerateCacheKey(string agentType, params object[] inputs)
    {
        if (string.IsNullOrWhiteSpace(agentType) || inputs == null || inputs.Length == 0)
            return null;

        try
        {
            using (var sha256 = SHA256.Create())
            {
                var sb = new StringBuilder();

                foreach (var input in inputs)
                {
                    if (input == null)
                        continue;

                    byte[] inputBytes = input switch
                    {
                        byte[] binary => binary,
                        string text => Encoding.UTF8.GetBytes(text),
                        int number => BitConverter.GetBytes(number),
                        long number => BitConverter.GetBytes(number),
                        _ => Encoding.UTF8.GetBytes(input.ToString() ?? "")
                    };

                    var hash = GetHash(inputBytes, sha256);
                    sb.Append(hash).Append("_");
                }

                var hashPart = sb.ToString().TrimEnd('_');
                return $"{agentType}_{hashPart}";
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Cache key generation failed: {ex.Message}");
            return null;
        }
    }

    public async Task<string> SetCachedResultAsync(
        string agentType,
        GenericAgentCacheItem result,
        params object[] inputs)
    {
        if (string.IsNullOrWhiteSpace(agentType) || result == null)
            return null;

        try
        {
            var cacheKey = GenerateCacheKey(agentType, inputs);
            if (cacheKey == null)
                return null;

            result.AgentType = agentType;
            result.CacheKey = cacheKey;
            result.CreatedAt = DateTime.UtcNow;

            var cache = _cacheManager.GetCache<string, GenericAgentCacheItem>(
                string.Format(CacheNameTemplate, agentType));

            // 24-hour sliding expiration
            await cache.SetAsync(cacheKey, result, TimeSpan.FromHours(24));

            // Track miss
            await UpdateStatisticsAsync(agentType, isHit: false);

            return cacheKey;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Cache storage failed: {ex.Message}");
            return null;
        }
    }

    public async Task ClearCacheByAgentAsync(string agentType)
    {
        try
        {
            // Clear statistics for this agent
            var statsCache = _cacheManager.GetCache<string, AgentCacheStatistics>(
                $"AgentCacheStats_{agentType}");
            await statsCache.RemoveAsync($"{agentType}_stats");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Cache clear failed: {ex.Message}");
        }
    }

    public async Task<AgentCacheStatistics> GetStatisticsAsync(string agentType)
    {
        try
        {
            var statsCache = _cacheManager.GetCache<string, AgentCacheStatistics>(
                $"AgentCacheStats_{agentType}");
            var stats = await statsCache.GetOrDefaultAsync($"{agentType}_stats")
                ?? new AgentCacheStatistics { AgentType = agentType };
            return stats;
        }
        catch
        {
            return new AgentCacheStatistics { AgentType = agentType };
        }
    }

    private async Task UpdateStatisticsAsync(string agentType, bool isHit)
    {
        try
        {
            var statsCache = _cacheManager.GetCache<string, AgentCacheStatistics>(
                $"AgentCacheStats_{agentType}");
            var statsKey = $"{agentType}_stats";
            var stats = await statsCache.GetOrDefaultAsync(statsKey)
                ?? new AgentCacheStatistics { AgentType = agentType };

            if (isHit)
                stats.CacheHits++;
            else
                stats.CacheMisses++;

            stats.LastUpdated = DateTime.UtcNow;

            await statsCache.SetAsync(statsKey, stats, TimeSpan.FromHours(24));
        }
        catch
        {
            // Silently fail - stats not critical
        }
    }

    private string GetHash(byte[] data, HashAlgorithm algorithm)
    {
        var hash = algorithm.ComputeHash(data);
        return Convert.ToBase64String(hash).Substring(0, 12);
    }
}

/// <summary>
/// Generic cache item for any agent
/// </summary>
[Serializable]
public class GenericAgentCacheItem
{
    /// <summary>
    /// Cache key
    /// </summary>
    public string CacheKey { get; set; }

    /// <summary>
    /// Agent type that produced this result
    /// </summary>
    public string AgentType { get; set; }

    /// <summary>
    /// Result data (could be image base64, text, json, etc.)
    /// </summary>
    public string ResultData { get; set; }

    /// <summary>
    /// Metadata about the result
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; }

    /// <summary>
    /// Quality/confidence score
    /// </summary>
    public float QualityScore { get; set; }

    /// <summary>
    /// Confidence score
    /// </summary>
    public float Confidence { get; set; }

    /// <summary>
    /// Description of what was processed
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// When result was cached
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// How long the operation took (ms)
    /// </summary>
    public long ProcessingTimeMs { get; set; }

    /// <summary>
    /// Raw API response for debugging
    /// </summary>
    public string RawApiResponse { get; set; }

    public GenericAgentCacheItem()
    {
        CreatedAt = DateTime.UtcNow;
        Metadata = new Dictionary<string, object>();
    }
}

/// <summary>
/// Cache statistics for an agent
/// </summary>
[Serializable]
public class AgentCacheStatistics
{
    public string AgentType { get; set; }
    public long CacheHits { get; set; }
    public long CacheMisses { get; set; }
    public DateTime LastUpdated { get; set; }

    public double HitRate => CacheHits + CacheMisses > 0
        ? (double)CacheHits / (CacheHits + CacheMisses) * 100
        : 0;
}
