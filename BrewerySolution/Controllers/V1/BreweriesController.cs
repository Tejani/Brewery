using Asp.Versioning;
using BrewerySolution.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BrewerySolution.Controllers.V1
{
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class BreweriesController : ControllerBase
    {
        private readonly IBreweryService _service;
        private readonly ILogger<BreweriesController> _logger;
        public BreweriesController(IBreweryService service,
        ILogger<BreweriesController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>
        /// Get breweries list. Supports: q (search), sortBy (name|city|distance),lat, lon, limit
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] string? q, [FromQuery]
                                            string? sortBy, [FromQuery] double? lat, [FromQuery] double? lon, [FromQuery]
                                            int limit = 50, CancellationToken ct = default)
        {
            try
            {
                if (limit <= 0) limit = 50;
                var data = await _service.GetBreweriesAsync(q, sortBy, lat, lon,
                limit, ct: ct);
                return Ok(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while getting breweries");
                return StatusCode(500, new
                {
                    Message = "Failed to retrieve breweries."
                });
            }
        }
        
        /// <summary>
        /// Autocomplete endpoint for brewery names
        /// </summary>
        [HttpGet("autocomplete")]
        public async Task<IActionResult> Autocomplete([FromQuery] string prefix,
        [FromQuery] int max = 10, CancellationToken ct = default)
        {
            try
            {
                var suggestions = await _service.AutocompleteAsync(prefix ??
                string.Empty, max, ct);
                return Ok(suggestions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Autocomplete failed");
                return StatusCode(500, new { Message = "Autocomplete failed" });
            }
        }
    }
}
