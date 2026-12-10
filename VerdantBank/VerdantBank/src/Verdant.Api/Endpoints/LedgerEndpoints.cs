using Microsoft.AspNetCore.Mvc;
using Verdant.Api.Ledger;
using Verdant.Contracts;

namespace Verdant.Api.Endpoints;

public static class LedgerEndpoints
{
    public static IEndpointRouteBuilder MapLedgerEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/health", () => Results.Ok(new { status = "ok", service = "Verdant.Api" }));

        api.MapGet("/accounts", (LedgerService ledger) =>
            Results.Ok(ledger.ListAccounts()));

        api.MapGet("/accounts/{id:guid}", (Guid id, LedgerService ledger) =>
            Run(() => Results.Ok(ledger.GetAccount(id))));

        api.MapGet("/accounts/{id:guid}/entries", (Guid id, LedgerService ledger) =>
            Run(() => Results.Ok(ledger.GetEntries(id))));

        api.MapPost("/accounts", (OpenAccountRequest request, LedgerService ledger) =>
            Run(() =>
            {
                var account = ledger.OpenAccount(request);
                return Results.Created($"/api/accounts/{account.Id}", account);
            }));

        api.MapPost("/accounts/{id:guid}/deposits", (Guid id, DepositRequest request, LedgerService ledger) =>
            Run(() => Results.Ok(ledger.Deposit(id, request))));

        api.MapPost("/transfers", (
                TransferRequest request,
                [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
                LedgerService ledger) =>
            Run(() => Results.Ok(ledger.Transfer(request, idempotencyKey))));

        api.MapGet("/ledger/trial-balance", (LedgerService ledger) =>
            Results.Ok(new { sumMinor = ledger.TrialBalanceMinor() }));

        return app;
    }

    private static IResult Run(Func<IResult> action)
    {
        try
        {
            return action();
        }
        catch (LedgerException ex)
        {
            var error = new ApiError(ex.Code, ex.Message);
            return ex.Code switch
            {
                "account_not_found" => Results.NotFound(error),
                "insufficient_funds" or "idempotency_key_reused" => Results.Conflict(error),
                _ => Results.BadRequest(error)
            };
        }
    }
}
