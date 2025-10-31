using BrewerySolution.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace BrewerySolution.Repositories
{
    public class CacheRepository : ICacheRepository
    {
        private readonly IMemoryCache _cache;
        public CacheRepository(IMemoryCache cache)
        {
            _cache = cache;
        }
        public async Task<T?> GetOrCreateAsync<T>(string key, Func<Task<T>>
        factory, TimeSpan absoluteExpiration, CancellationToken ct = default)
        {
            if (_cache.TryGetValue(key, out T? value)) return value;
            // create and cache
            var result = await factory();
            var options = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = absoluteExpiration
            };
            _cache.Set(key, result, options);

            return result;
        }
        public void Remove(string key) => _cache.Remove(key);
    }
}
