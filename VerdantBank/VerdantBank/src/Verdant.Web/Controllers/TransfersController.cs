using Microsoft.AspNetCore.Mvc;
using Verdant.Contracts;
using Verdant.Web.Models;
using Verdant.Web.Services;

namespace Verdant.Web.Controllers;

public class TransfersController(VerdantApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> New(Guid? from, CancellationToken ct)
    {
        var accounts = (await api.GetAccountsAsync(ct)).Value ?? [];
        return View(new TransferViewModel
        {
            Accounts = accounts,
            FromAccountId = from ?? accounts.FirstOrDefault()?.Id ?? Guid.Empty
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> New(TransferViewModel model, CancellationToken ct)
    {
        model.Accounts = (await api.GetAccountsAsync(ct)).Value ?? [];

        if (!MoneyFormatter.TryParseMinor(model.Amount, out var minor))
        {
            ModelState.AddModelError(nameof(model.Amount), "Enter an amount greater than zero, with at most two decimals.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await api.TransferAsync(
            new TransferRequest(model.FromAccountId, model.ToAccountId, minor, model.Reference),
            model.IdempotencyKey.ToString(),
            ct);

        if (!result.Ok)
        {
            ModelState.AddModelError(string.Empty, result.Error!.Message);
            return View(model);
        }

        TempData["Success"] = $"Sent {MoneyFormatter.Format(minor)}.";
        return RedirectToAction("Details", "Accounts", new { id = model.FromAccountId });
    }
}
