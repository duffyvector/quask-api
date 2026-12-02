using System;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Runtime.Caching;
using vectorapp.ReferenceData.Dtos;

namespace vectorapp.ReferenceData;

public class ReferenceDataCacheManager(ICacheManager cacheManager) : IReferenceDataCacheManager
{
    private const string BootstrapCacheName = "ReferenceData:Bootstrap";
    private const string VersionCacheName = "ReferenceData:Version";

    private readonly ICacheManager _cacheManager = cacheManager;

    public async Task<ReferenceBootstrapDto> GetBootstrapAsync(int? tenantId, Func<Task<ReferenceBootstrapDto>> factory)
    {
        var key = BuildTenantKey(tenantId);

        var bootstrapCache = _cacheManager.GetCache<string, string>(BootstrapCacheName);
        var cachedJson = bootstrapCache.GetOrDefault(key);

        if (!string.IsNullOrWhiteSpace(cachedJson))
        {
            var cached = JsonSerializer.Deserialize<ReferenceBootstrapDto>(cachedJson);
            if (cached != null)
            {
                return cached;
            }
        }

        var fresh = await factory();

        if (fresh.Version <= 0)
        {
            fresh.Version = await GetVersionAsync(tenantId);
        }

        if (fresh.GeneratedAtUtc == default)
        {
            fresh.GeneratedAtUtc = DateTime.UtcNow;
        }

        bootstrapCache.Set(key, JsonSerializer.Serialize(fresh));
        return fresh;
    }

    public Task<long> GetVersionAsync(int? tenantId)
    {
        var key = BuildTenantKey(tenantId);
        var versionCache = _cacheManager.GetCache<string, long>(VersionCacheName);

        var version = versionCache.GetOrDefault(key);
        if (version <= 0)
        {
            version = DateTime.UtcNow.Ticks;
            versionCache.Set(key, version);
        }

        return Task.FromResult(version);
    }

    public Task BumpVersionAndInvalidateAsync(int? tenantId)
    {
        var key = BuildTenantKey(tenantId);

        _cacheManager.GetCache<string, string>(BootstrapCacheName).Remove(key);
        _cacheManager.GetCache<string, long>(VersionCacheName).Set(key, DateTime.UtcNow.Ticks);

        return Task.CompletedTask;
    }

    private static string BuildTenantKey(int? tenantId)
    {
        return tenantId.HasValue ? $"tenant:{tenantId.Value}" : "host";
    }
}
