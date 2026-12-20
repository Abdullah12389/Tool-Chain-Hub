using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace toolhub.Services;

public class CacheKeyHelper
{
    private readonly IDistributedCache _cache;
    private readonly ConcurrentDictionary<string, byte> _trackedKeys = new();

    public static readonly DistributedCacheEntryOptions Sliding20Minutes = new()
    {
        SlidingExpiration = TimeSpan.FromMinutes(20)
    };

    public CacheKeyHelper(IDistributedCache cache)
    {
        _cache = cache;
    }

    public string ToolsPageKey(int page) => $"tools:page:{page}";
    public string WorkflowsPageKey(int page) => $"workflows:public:page:{page}";
    public string IssuesPageKey(int workflowId, int page) => $"issues:wf:{workflowId}:page:{page}";
    public string AdminUsersPageKey(int page, string? term)
    {
        string normalized = string.IsNullOrWhiteSpace(term) ? "_" : term.Trim().ToLowerInvariant();
        return $"admin:users:page:{page}:q:{normalized}";
    }

    public async Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> factory)
    {
        var cachedJson = await _cache.GetStringAsync(key);
        if (!string.IsNullOrEmpty(cachedJson))
        {
            var deserialized = JsonSerializer.Deserialize<T>(cachedJson);
            if (deserialized != null)
            {
                return deserialized;
            }
        }

        var value = await factory();
        var serialized = JsonSerializer.Serialize(value);
        await _cache.SetStringAsync(key, serialized, Sliding20Minutes);
        _trackedKeys.TryAdd(key, 0);
        return value;
    }

    public async Task InvalidatePrefixAsync(string prefix)
    {
        var keys = _trackedKeys.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList();
        foreach (var key in keys)
        {
            await _cache.RemoveAsync(key);
            _trackedKeys.TryRemove(key, out _);
        }
    }

    public Task InvalidateToolsAsync() => InvalidatePrefixAsync("tools:");
    public Task InvalidateWorkflowsAsync() => InvalidatePrefixAsync("workflows:");
    public Task InvalidateIssuesAsync(int workflowId) => InvalidatePrefixAsync($"issues:wf:{workflowId}:");
    public Task InvalidateAdminUsersAsync() => InvalidatePrefixAsync("admin:users:");
}
