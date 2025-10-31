using BrewerySolution.Dto;
using BrewerySolution.Interfaces;
using BrewerySolution.Mapper;
using BrewerySolution.Models;
using BrewerySolution.Utilities;
using System.Text.Json;

namespace BrewerySolution.Services
{
    public class BreweryService : IBreweryService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IBreweryMapper _mapper;
        private readonly ICacheRepository _cache;
        private readonly ILogger<BreweryService> _logger;
        private readonly TimeSpan _cacheTtl;
        private const string _cacheKey = "openbrewery:all";
        public BreweryService(IHttpClientFactory httpClientFactory, IBreweryMapper
        mapper, ICacheRepository cache, IConfiguration configuration,
        ILogger<BreweryService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _mapper = mapper;
            _cache = cache;
            _logger = logger;
            var minutes = configuration.GetValue<int?
            >("BreweryApi:CacheMinutes") ?? 10;
            _cacheTtl = TimeSpan.FromMinutes(minutes);
        }
        public async Task<IEnumerable<Brewery>> GetBreweriesAsync(string? query =
        null, string? sortBy = null, double? lat = null, double? lon = null, int limit
        = 50, bool autocomplete = false, CancellationToken ct = default)
        {
            var raw = await
            _cache.GetOrCreateAsync<IEnumerable<BreweryDto>>(_cacheKey, async () =>
            {
                _logger.LogInformation("Fetching breweries from external API");
                var client = _httpClientFactory.CreateClient("openbrewery");

                var accum = new List<BreweryDto>();
                var perPage = 50;
                var pages = 3;
                for (int p = 1; p <= pages; p++)
                {
                    var resp = await client.GetAsync($"/v1/breweries?page={p} & per_page ={perPage} ", ct);
                    resp.EnsureSuccessStatusCode();
                    var s = await resp.Content.ReadAsStringAsync(ct);
                    var list = JsonSerializer.Deserialize<List<BreweryDto>>(s, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<BreweryDto>();
                    accum.AddRange(list);
                }
                return accum.AsEnumerable();
            }, _cacheTtl, ct);

            // Map
            var mapped = raw.Select(r => _mapper.Map(r));

            // apply search
            if (!string.IsNullOrWhiteSpace(query))
            {
                var qLower = query.Trim().ToLowerInvariant();
                mapped = mapped.Where(b =>
                (!string.IsNullOrEmpty(b.Name) &&
                b.Name.ToLowerInvariant().Contains(qLower)) ||
                (!string.IsNullOrEmpty(b.City) &&
                b.City.ToLowerInvariant().Contains(qLower)) ||
                (!string.IsNullOrEmpty(b.State) &&
                b.State.ToLowerInvariant().Contains(qLower))
                );
            }

            // calculate distance if lat/lon provided
            if (lat.HasValue && lon.HasValue)
            {
                foreach (var m in mapped)
                {
                    if (m.Latitude.HasValue && m.Longitude.HasValue)
                    {
                        m.DistanceKm = GeoUtils.HaversineDistanceKm(lat.Value, lon.Value, m.Latitude.Value, m.Longitude.Value);
                    }
                }
            }

            // Sorting
            mapped = sortBy?.ToLowerInvariant() switch
            {
                "name" => mapped.OrderBy(b => b.Name),
                "city" => mapped.OrderBy(b => b.City),
                "distance" when lat.HasValue && lon.HasValue => mapped.OrderBy(b =>
                b.DistanceKm ?? double.MaxValue),
                _ => mapped
            };

            // limit
            var result = mapped.Take(limit).ToList();

            // autocomplete behaviour: return only names if requested (consumer of            autocomplete endpoint)
            if (autocomplete)
            {
                // consumer should call AutocompleteAsync instead; but we support it                here by returning mapped results
            }
            return result;
        }
        public async Task<IEnumerable<string>> AutocompleteAsync(string prefix, int
        max = 10, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(prefix)) return
            Enumerable.Empty<string>();
            var all = await GetBreweriesAsync(limit: 500, ct: ct); // cached call
            var p = prefix.Trim().ToLowerInvariant();
            var suggestions = all.Select(b => b.Name)
            .Where(n => !string.IsNullOrWhiteSpace(n) &&
            n.ToLowerInvariant().StartsWith(p))
            .Distinct()
            .Take(max);
            return suggestions;
        }

    }
}
