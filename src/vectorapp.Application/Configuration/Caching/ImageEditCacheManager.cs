using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Runtime.Caching;
using Abp.UI;

namespace vectorapp.Configuration.Caching;

/// <summary>
/// Manager for caching image edit requests and results
/// Uses ABP's multi-layer caching: In-Memory (L1) and Redis (L2)
/// Reduces API calls and speeds up testing/development
/// </summary>
public interface IImageEditCacheManager : ITransientDependency
{
    /// <summary>
    /// Gets a cached image edit result by cache key
    /// </summary>
    Task<ImageEditCacheItem> GetCachedResultAsync(string cacheKey);

    /// <summary>
    /// Generates a cache key from image data and prompt
    /// </summary>
    string GenerateCacheKey(byte[] imageData, string prompt, byte[] referenceImageData = null);

    /// <summary>
    /// Stores an image edit result in cache
    /// </summary>
    Task<string> SetCachedResultAsync(
        byte[] imageData,
        string prompt,
        ImageEditCacheItem result,
        byte[] referenceImageData = null);

    /// <summary>
    /// Clears all image edit cache entries
    /// </summary>
    Task ClearCacheAsync();

    /// <summary>
    /// Gets cache statistics for monitoring
    /// </summary>
    Task<ImageEditCacheStatistics> GetCacheStatisticsAsync();
}

public class ImageEditCacheManager : IImageEditCacheManager
{
    private const string CacheName = "ImageEditCache";
    private const string StatisticsCacheName = "ImageEditCacheStatistics";

    private readonly ITypedCache<string, ImageEditCacheItem> _cache;
    private readonly ITypedCache<string, ImageEditCacheStatistics> _statisticsCache;

    public ImageEditCacheManager(ICacheManager cacheManager)
    {
        _cache = cacheManager.GetCache<string, ImageEditCacheItem>(CacheName);
        _statisticsCache = cacheManager.GetCache<string, ImageEditCacheStatistics>(StatisticsCacheName);
    }

    public async Task<ImageEditCacheItem> GetCachedResultAsync(string cacheKey)
    {
        if (string.IsNullOrWhiteSpace(cacheKey))
            return null;

        try
        {
            var result = await _cache.GetOrDefaultAsync(cacheKey);

            if (result != null)
            {
                // Update hit count
                await UpdateStatisticsAsync(isHit: true);
            }

            return result;
        }
        catch (Exception ex)
        {
            // Log but don't fail - cache is optional
            System.Diagnostics.Debug.WriteLine($"Cache retrieval failed: {ex.Message}");
            return null;
        }
    }

    public string GenerateCacheKey(byte[] imageData, string prompt, byte[] referenceImageData = null)
    {
        if (imageData == null || string.IsNullOrWhiteSpace(prompt))
            return null;

        try
        {
            // Create a hash of image data + prompt + reference image
            using (var sha256 = SHA256.Create())
            {
                var imageHash = GetHash(imageData, sha256);
                var promptHash = GetHash(Encoding.UTF8.GetBytes(prompt), sha256);
                var referenceHash = referenceImageData != null ? GetHash(referenceImageData, sha256) : "none";

                // Format: imageHash_promptHash_referenceHash
                var cacheKey = $"{imageHash}_{promptHash}_{referenceHash}";
                return cacheKey;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Cache key generation failed: {ex.Message}");
            return null;
        }
    }

    public async Task<string> SetCachedResultAsync(
        byte[] imageData,
        string prompt,
        ImageEditCacheItem result,
        byte[] referenceImageData = null)
    {
        if (imageData == null || string.IsNullOrWhiteSpace(prompt) || result == null)
            return null;

        try
        {
            var cacheKey = GenerateCacheKey(imageData, prompt, referenceImageData);
            if (cacheKey == null)
                return null;

            result.CacheKey = cacheKey;
            result.OriginalImageHash = GenerateCacheKey(imageData, "image_hash");

            if (referenceImageData != null)
            {
                result.ReferenceImageHash = GenerateCacheKey(referenceImageData, "reference_hash");
                result.IsTwoReferenceEdit = true;
            }

            // Cache with 24-hour sliding expiration (appropriate for test/dev)
            await _cache.SetAsync(cacheKey, result, TimeSpan.FromHours(24));

            // Update statistics
            await UpdateStatisticsAsync(isHit: false);

            return cacheKey;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Cache storage failed: {ex.Message}");
            return null;
        }
    }

    public async Task ClearCacheAsync()
    {
        try
        {
            // Clear the cache through ICacheManager
            // Note: The typed cache doesn't have a direct clear,
            // so we would need to track keys manually for true clearing
            // For now, statistics are cleared
            var statsKey = "ImageEditCacheStats";
            await _statisticsCache.RemoveAsync(statsKey);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Cache clear failed: {ex.Message}");
        }
    }

    public async Task<ImageEditCacheStatistics> GetCacheStatisticsAsync()
    {
        try
        {
            var statsKey = "ImageEditCacheStats";
            var stats = await _statisticsCache.GetOrDefaultAsync(statsKey);
            return stats ?? new ImageEditCacheStatistics();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Statistics retrieval failed: {ex.Message}");
            return new ImageEditCacheStatistics();
        }
    }

    private async Task UpdateStatisticsAsync(bool isHit)
    {
        try
        {
            var statsKey = "ImageEditCacheStats";
            var stats = await _statisticsCache.GetOrDefaultAsync(statsKey) ?? new ImageEditCacheStatistics();

            if (isHit)
                stats.CacheHits++;
            else
                stats.CacheMisses++;

            stats.LastUpdated = DateTime.UtcNow;

            // Store for 24 hours
            await _statisticsCache.SetAsync(statsKey, stats, TimeSpan.FromHours(24));
        }
        catch
        {
            // Silently fail - statistics are not critical
        }
    }

    private string GetHash(byte[] data, HashAlgorithm algorithm)
    {
        var hash = algorithm.ComputeHash(data);
        return Convert.ToBase64String(hash).Substring(0, 12); // Short hash
    }
}

public class ImageEditCacheStatistics
{
    public long CacheHits { get; set; }
    public long CacheMisses { get; set; }
    public DateTime LastUpdated { get; set; }

    public double HitRate => CacheHits + CacheMisses > 0
        ? (double)CacheHits / (CacheHits + CacheMisses) * 100
        : 0;
}
