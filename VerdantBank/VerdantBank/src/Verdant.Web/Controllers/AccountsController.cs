using Microsoft.AspNetCore.Mvc;
using Verdant.Contracts;
using Verdant.Web.Models;
using Verdant.Web.Services;

namespace Verdant.Web.Controllers;

public class AccountsController(VerdantApiClient api) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await api.GetAccountsAsync(ct);
        return View(new DashboardViewModel
        {
            Accounts = result.Value ?? [],
            Error = result.Error?.Message
        });
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var account = await api.GetAccountAsync(id, ct);
        if (!account.Ok)
        {
            return account.Error!.Code == "account_not_found" ? NotFound() : View("Error");
        }

        var entries = await api.GetEntriesAsync(id, ct);
        return View(new AccountDetailsViewModel
        {
            Account = account.Value!,
            Entries = entries.Value ?? []
        });
    }

    [HttpGet]
    public IActionResult Open() => View(new OpenAccountViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(OpenAccountViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await api.OpenAccountAsync(new OpenAccountRequest(model.OwnerName, model.Type), ct);
        if (!result.Ok)
        {
            ModelState.AddModelError(string.Empty, result.Error!.Message);
            return View(model);
        }

        TempData["Success"] = "Account opened. Add some sandbox money to get started.";
        return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Deposit(Guid id, string? amount, string? reference, CancellationToken ct)
    {
        if (!MoneyFormatter.TryParseMinor(amount, out var minor))
        {
            TempData["Error"] = "Enter an amount greater than zero, with at most two decimals.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await api.DepositAsync(id, new DepositRequest(minor, reference), ct);
        if (result.Ok)
        {
            TempData["Success"] = $"Added {MoneyFormatter.Format(minor)} to the account.";
        }
        else
        {
            TempData["Error"] = result.Error!.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
