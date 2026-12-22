using KB.Application.Maps;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace KB.Infrastructure.Maps;

public sealed class MemoryMapCache(IOptions<MapsOptions> options) : IMapCache, IDisposable
{
    private readonly MemoryCache _cache = new(new MemoryCacheOptions
    {
        SizeLimit = options.Value.CacheSizeLimit,
    });

    public bool TryGet<T>(string key, out T? value) =>
        _cache.TryGetValue(key, out value);

    public void Set<T>(string key, T value, TimeSpan ttl)
    {
        _cache.Set(key, value, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl,
            Size = 1,
        });
    }

    public void Dispose() => _cache.Dispose();
}
