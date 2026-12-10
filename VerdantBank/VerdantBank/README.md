# Verdant Bank

**Money that adds up.**

Verdant Bank is a sandbox banking platform built on a double-entry ledger. Every transfer is recorded twice, once as a debit and once as a credit, so the sum of every balance in the system is always exactly zero. Open accounts, move money, and watch the ledger keep its promise.

> **Verdant is demonstration software.** It is not a licensed bank, holds no real money and has no real customers. "Verdant Bank" and the fictional bank code `VRDN` are placeholders: run a trademark and domain search before using the name publicly.

## What it does today

- Open current and savings accounts, each with a structurally valid Bulgarian-format IBAN (mod-97 check digits)
- Add sandbox money, funded from an internal settlement account so the books still balance
- Send money between accounts: all-or-nothing, overdrafts refused
- Idempotent payments: a double click or retry sends the money once
- Per-account ledger showing every debit and credit, newest first
- A trial-balance endpoint that proves the whole ledger sums to zero

## Solution layout

```
VerdantBank.sln
src/
  Verdant.Contracts/   Shared DTOs, enums, money formatting and JSON conventions
  Verdant.Api/         ASP.NET Core minimal API + the in-memory double-entry ledger
  Verdant.Web/         ASP.NET Core MVC customer site (Razor views, CSS, SVG images)
tests/
  Verdant.Tests/       xUnit tests for the ledger, IBANs and money formatting
docs/
  FRAMEWORKS.md        Frameworks, libraries and conventions
  DEVELOPMENT_PLAN.md  Staged roadmap from ledger core to product
```

The web project never touches the ledger directly. It talks to the API through a typed `HttpClient`, and both sides share the types in `Verdant.Contracts`.

## Run it

You need the **.NET 10 SDK**.

```bash
# terminal 1: the banking API (http://localhost:5101)
dotnet run --project src/Verdant.Api

# terminal 2: the customer website (http://localhost:5201)
dotnet run --project src/Verdant.Web

# tests
dotnet test
```

Start the API first. It seeds three demo accounts (Maria Ivanova's current and savings accounts, and Georgi Dimitrov's current account) so the website is not empty. Data lives in memory and resets whenever the API restarts.

The website finds the API through `Api:BaseUrl` in `src/Verdant.Web/appsettings.json`.

## API

| Method | Route | Purpose |
|--------|-------|---------|
| GET | `/api/health` | Liveness check |
| GET | `/api/accounts` | List customer accounts |
| POST | `/api/accounts` | Open an account |
| GET | `/api/accounts/{id}` | One account with its current balance |
| GET | `/api/accounts/{id}/entries` | Ledger entries, newest first |
| POST | `/api/accounts/{id}/deposits` | Add sandbox money |
| POST | `/api/transfers` | Send money (optional `Idempotency-Key` header) |
| GET | `/api/ledger/trial-balance` | Sum of all balances (must be `0`) |

Errors return `{ "code": "...", "message": "..." }` with `404` for unknown accounts, `409` for insufficient funds or a reused idempotency key, and `400` for invalid input.

## Ground rules baked into the code

1. **Money is whole minor units (cents) in a `long`.** Never floating point.
2. **Balances are never stored.** They are recomputed from the entries.
3. **Entries are append-only.** Mistakes are fixed with new entries, not edits.
4. **Every transfer is two entries** of equal amount, so the trial balance is always zero.
5. **The API validates everything.** The website only makes validation friendlier.

## Where it goes next

See [`docs/DEVELOPMENT_PLAN.md`](docs/DEVELOPMENT_PLAN.md). The frameworks in use and planned are in [`docs/FRAMEWORKS.md`](docs/FRAMEWORKS.md).
