# Development Plan

Legend: ✅ done · 🔲 to do

The order matters. Each stage leaves the product working, and everything later rests on the ledger, so the ledger gets the most testing.

## Stage 0: Scaffold ✅

- ✅ Solution with four projects: Contracts, Api, Web, Tests
- ✅ Product identity: name, logo, green palette, hero, icons
- ✅ Customer website: home, accounts, account details, open account, send money

## Stage 1: The ledger core ✅ (in memory)

- ✅ Accounts with valid IBANs
- ✅ Double-entry model: every transfer is a debit and a credit of equal amount
- ✅ Balances recomputed from entries, never stored
- ✅ Trial balance that must equal zero
- ✅ Tests for balance, entry pairing and the trial balance
- 🔲 Property-based tests: random sequences of operations never break the trial balance
- 🔲 Reversal entries (correct a mistake with a new pair of entries, never an edit)

## Stage 2: Safe transfers 🔄

- ✅ All-or-nothing transfers; insufficient funds refused
- ✅ Idempotency keys; reuse with a different payload is rejected
- ✅ Concurrency test: 100 parallel transfers can never overdraw an account
- 🔲 Persist with EF Core + SQLite; wrap each transfer in a real database transaction
- 🔲 Replace the single in-process lock with row-level locking or optimistic concurrency
- 🔲 Crash test: kill the process mid-transfer and prove nothing is half-posted
- 🔲 Idempotency keys stored in the database with an expiry

## Stage 3: Users and security 🔲

- 🔲 Registration and login (ASP.NET Core Identity)
- 🔲 Roles: customer, support, administrator
- 🔲 Authorization: a customer can only see and use their own accounts
- 🔲 Append-only audit log: who did what, when, from where
- 🔲 Rate limiting and lockout on repeated failed logins
- 🔲 Anti-forgery, secure cookies and security headers reviewed

## Stage 4: Banking features 🔲

- 🔲 Statements by period, exportable as PDF and CSV
- 🔲 Standing orders and scheduled payments
- 🔲 Interest on savings accounts (daily accrual, monthly posting)
- 🔲 Fees and a fee schedule
- 🔲 Multiple currencies with exchange rates
- 🔲 Pagination and filtering for large ledgers

## Stage 5: Risk and operations 🔲

- 🔲 Fraud rules: unusual amounts, rapid repeated transfers, new payees
- 🔲 Account freezes and holds
- 🔲 Admin panel to review flagged activity
- 🔲 Daily reconciliation report proving the books add up
- 🔲 Structured logging and health checks

## Stage 6: Make it a product 🔲

- 🔲 Responsive redesign pass and accessibility audit (keyboard, screen reader, contrast)
- 🔲 Notifications (email first)
- 🔲 Public API with OpenAPI documentation and API keys
- 🔲 Docker image, CI pipeline and a hosted demo
- 🔲 Optional: connect to a licensed partner through an open-banking or banking-as-a-service API

## Definition of done (every stage)

1. New behaviour has tests, with failure cases written before happy paths.
2. `dotnet build` has no warnings and `dotnet test` is green.
3. The trial balance is still zero after every test scenario.
4. The README and these documents are updated.

## Key risks

| Risk | Mitigation |
|------|------------|
| Money created or lost in a race condition | Database transactions, concurrency tests, trial-balance checks |
| Double charges from retries | Idempotency keys end to end |
| Floating-point rounding | `long` minor units only; no `double` or `float` for money |
| Scope creep into "real bank" territory | Stay a sandbox; real money would require a licensed partner |
| Name or brand conflict | Trademark and domain check before any public launch |
