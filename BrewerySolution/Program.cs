using Asp.Versioning;
using BrewerySolution.Interfaces;
using BrewerySolution.Mapper;
using BrewerySolution.Middleware;
using BrewerySolution.Repositories;
using BrewerySolution.Services;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
// Logging is configured by default
// Add services
builder.Services.AddControllers();
// API versioning
builder.Services.AddApiVersioning(options =>
{
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.ReportApiVersions = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
});

// HttpClient for OpenBrewery
builder.Services.AddHttpClient("openbrewery", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["BreweryApi:BaseUrl"] ??
    "https://api.openbrewerydb.org");
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});

// Memory cache repository
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ICacheRepository, CacheRepository>();

// Mapper and service
builder.Services.AddScoped<IBreweryMapper, BreweryMapper>();
builder.Services.AddScoped<IBreweryService, BreweryService>();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Brewery API",
        Version = "v1"
    });
});
var app = builder.Build();

// Global error handling
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.UseSwagger();
app.UseSwaggerUI();
app.Run();

