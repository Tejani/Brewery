using BrewerySolution.Models;

namespace BrewerySolution.Interfaces;

public interface IBreweryService
{
    Task<IEnumerable<Brewery>> GetBreweriesAsync(string? query = null, string? sortBy = null, double? lat = null, double? lon = null, int limit = 50, bool autocomplete = false, CancellationToken ct = default);

    Task<IEnumerable<string>> AutocompleteAsync(string prefix, int max = 10, CancellationToken ct = default);
}
