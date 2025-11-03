# BrewerySolution (.NET 8)

## Overview
BrewerySolution exposes a versioned REST API that fetches brewery data from the OpenBrewery API, maps to a domain model, caches results, supports search/sort/autocomplete, and optionally persists to a DB.

## Summary
### Architecture & SOLID

- Clear layers: Controllers → Services → Repositories → Data / Entities. Mapping separated (Mapper).
Depend on interfaces (DI) to make classes testable and replaceable.
- Single Responsibility: each class does one job (e.g., BreweryService handles orchestration; BreweryRepository persistence).
- Open/Closed: behaviors can be extended (add new repository or mapper) without modifying core logic.

## Scalability & performance

- Use IHttpClientFactory (no socket exhaustion).
- Add resilience and retries with Polly policies on HTTP calls.
- Cache external API results with IMemoryCache and prevent thundering-herd with a SemaphoreSlim (or GetOrCreateAsync trusting cache).
- Provide background refresh (IHostedService) to keep cached dataset warm and reduce latency.
- Support pageable results and server-side filtering to avoid huge in-memory collections (we fetch limited pages or let clients specify pagination).
- Persist to SQLite/EF for more durable, searchable storage (optional).

## Testability

- All external dependencies are interfaces (IHttpClientFactory, IRepository/ICache, IConfiguration, ILogger).
- Use real ConfigurationBuilder in tests rather than mocking IConfiguration.GetValue<T> extension.
- Mock HttpMessageHandler to control HttpClient responses.
- Mock cache to return data or to invoke the provided factory function (for cache-miss path) — use Moq’s Returns overload that calls the factory.

## Reliability & Observability

- Structured logging with ILogger<T>.
- Global exception handler returning friendly JSON for unexpected errors.
- Swagger + versioned API docs (using Asp.Versioning.* packages).

## Design highlights
- Clean layered architecture: Controllers -> Services -> Repository -> Data/Entities
- DI via interfaces for testability
- Cache TTL and background refresh to minimize external API calls
- HttpClientFactory + Polly for resilience
- API versioning (Asp.Versioning.Mvc)
- Unit tests using xUnit + Moq

## Run
1. Install .NET 8 SDK.
2. `dotnet restore`
3. `dotnet run --project BrewerySolution`

Swagger UI: `https://localhost:{port}/swagger`

## Tests
From solution root:
