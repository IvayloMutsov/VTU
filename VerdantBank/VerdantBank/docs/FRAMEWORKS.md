# Frameworks and Libraries

## In use now

| Area | Choice | Why |
|------|--------|-----|
| Runtime | **.NET 10** (LTS), C# 14 | Current long-term-support release; supported until late 2028 |
| API | **ASP.NET Core minimal APIs** | Small surface, endpoints grouped under `/api`, no controller ceremony for a JSON service |
| Website | **ASP.NET Core MVC** with Razor views | Server-rendered, fast to build, easy to reason about; typed `HttpClient` talks to the API |
| Shared library | **Class library** (`Verdant.Contracts`) | One set of DTOs and JSON rules (`VerdantJson`) used by the API, the website and tests |
| Tests | **xUnit** + `Microsoft.NET.Test.Sdk` | Standard .NET test stack; `dotnet test` runs everything |
| Styling | Hand-written **CSS** (`wwwroot/css/site.css`) | No framework, no build step. Green palette defined as CSS variables |
| Images | **SVG** (`wwwroot/img`) | Resolution-independent logo, hero, icons and patterns; no binary assets to manage |
| Storage | **In-memory** `LedgerService` | Stages 1 and 2 focus on correctness; persistence comes next |

No third-party NuGet packages are used by the application projects. The only packages are the test tooling.

## Planned

| Stage | Addition | Purpose |
|-------|----------|---------|
| 2 | **EF Core** + **SQLite** (later PostgreSQL) | Real transactions, so "atomic transfer" means a database guarantee |
| 3 | **ASP.NET Core Identity** + JWT or cookie auth | Registration, login, roles, per-user authorization |
| 3 | **Serilog** | Structured logging and an audit trail |
| 4 | **Hosted services / Quartz.NET** | Scheduled and recurring payments, interest runs |
| 4 | **Polly** (`Microsoft.Extensions.Http.Resilience`) | Retries and timeouts between the website and the API |
| 5 | **FluentValidation** | Reusable validation rules for requests |
| 5 | **Testcontainers** | Integration tests against a real PostgreSQL |
| 6 | **OpenAPI** (`Microsoft.AspNetCore.OpenApi`) | Documented, explorable API for partners and mobile clients |
| 6 | **Docker** + GitHub Actions | Repeatable builds and deployment |

## Conventions

- **Money:** `long` minor units (cents). Formatting and parsing live only in `MoneyFormatter`.
- **Currency:** EUR (Bulgaria joined the euro area on 1 January 2026). Multi-currency is a Stage 4 topic.
- **Time:** always `DateTimeOffset` in UTC at rest; converted to local time only for display. The ledger takes a `TimeProvider`, so tests can control the clock.
- **Errors:** domain failures throw `LedgerException(code, message)`; the API maps codes to HTTP status codes and returns `ApiError`.
- **JSON:** camelCase, enums as strings, configured once in `VerdantJson`.
- **Nullable reference types** and implicit usings are on in every project.
