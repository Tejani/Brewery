namespace BrewerySolution.Interfaces;

public interface ICacheRepository
{
    Task<T?> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan absoluteExpiration, CancellationToken ct = default);
    void Remove(string key);
}
