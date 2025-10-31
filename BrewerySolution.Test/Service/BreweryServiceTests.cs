using BrewerySolution.Dto;
using BrewerySolution.Interfaces;
using BrewerySolution.Mapper;
using BrewerySolution.Models;
using BrewerySolution.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using System.Net;
using System.Text;
using System.Text.Json;

namespace BrewerySolution.Tests.Services
{
    public class BreweryServiceTests
    {
        private readonly Mock<IHttpClientFactory> _httpClientFactoryMock;
        private readonly Mock<IBreweryMapper> _mapperMock;
        private readonly Mock<ICacheRepository> _cacheMock;
        private readonly Mock<ILogger<BreweryService>> _loggerMock;
        private readonly IConfiguration _config;
        private readonly BreweryService _service;

        public BreweryServiceTests()
        {
            _httpClientFactoryMock = new Mock<IHttpClientFactory>();
            _mapperMock = new Mock<IBreweryMapper>();
            _cacheMock = new Mock<ICacheRepository>();
            _loggerMock = new Mock<ILogger<BreweryService>>();

            var inMemorySettings = new Dictionary<string, string> {
                {"BreweryApi:CacheMinutes", "10"}
            };
            _config = new ConfigurationBuilder()
                .AddInMemoryCollection(inMemorySettings)
                .Build();

            _service = new BreweryService(
                _httpClientFactoryMock.Object,
                _mapperMock.Object,
                _cacheMock.Object,
                _config,
                _loggerMock.Object
            );
        }

        [Fact]
        public async Task GetBreweriesAsync_ShouldReturnMappedResults_WhenCacheIsEmpty()
        {
            // Arrange
            var breweryDtos = new List<BreweryDto>
            {
                new BreweryDto { name = "Austin Beerworks", city = "Austin", state = "TX" },
                new BreweryDto { name = "Dallas Brewery", city = "Dallas", state = "TX" }
            };

            var breweryModels = breweryDtos.Select(d => new Brewery
            {
                Name = d.name,
                City = d.city,
                State = d.state
            }).ToList();

            // Mock mapper
            _mapperMock.Setup(m => m.Map(It.IsAny<BreweryDto>()))
                       .Returns((BreweryDto dto) => new Brewery
                       {
                           Name = dto.name,
                           City = dto.city,
                           State = dto.state
                       });

            // Setup HTTP mock for 3 pages
            var handlerMock = new Mock<HttpMessageHandler>();
            handlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync((HttpRequestMessage request, CancellationToken token) =>
                {
                    var json = JsonSerializer.Serialize(breweryDtos);
                    return new HttpResponseMessage
                    {
                        StatusCode = HttpStatusCode.OK,
                        Content = new StringContent(json, Encoding.UTF8, "application/json")
                    };
                });

            var httpClient = new HttpClient(handlerMock.Object)
            {
                BaseAddress = new Uri("https://api.openbrewerydb.org")
            };
            _httpClientFactoryMock.Setup(f => f.CreateClient("openbrewery"))
                .Returns(httpClient);

            // Simulate cache miss (forces HTTP call)
            _cacheMock.Setup(c => c.GetOrCreateAsync(
                    It.IsAny<string>(),
                    It.IsAny<Func<Task<IEnumerable<BreweryDto>>>>(),
                    It.IsAny<TimeSpan>(),
                    It.IsAny<CancellationToken>()))
                .Returns<string, Func<Task<IEnumerable<BreweryDto>>>, TimeSpan, CancellationToken>(
                    async (key, factory, ttl, token) => await factory());

            // Act
            var result = (await _service.GetBreweriesAsync()).ToList();

            // Assert
            Assert.NotEmpty(result);
            Assert.Contains("Austin Beerworks", result.Select(b => b.Name));
        }
    }
}
