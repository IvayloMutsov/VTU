using System.ComponentModel.DataAnnotations;
using Verdant.Contracts;

namespace Verdant.Web.Models;

public sealed class DashboardViewModel
{
    public IReadOnlyList<AccountDto> Accounts { get; init; } = [];
    public long TotalMinor => Accounts.Sum(a => a.BalanceMinor);
    public string? Error { get; init; }
}

public sealed class AccountDetailsViewModel
{
    public required AccountDto Account { get; init; }
    public IReadOnlyList<LedgerEntryDto> Entries { get; init; } = [];
}

public sealed class OpenAccountViewModel
{
    [Required(ErrorMessage = "Enter the account holder's name.")]
    [StringLength(80, ErrorMessage = "The name can be at most 80 characters.")]
    public string OwnerName { get; set; } = "";

    public AccountType Type { get; set; } = AccountType.Current;
}

public sealed class TransferViewModel
{
    public Guid FromAccountId { get; set; }
    public Guid ToAccountId { get; set; }

    [Required(ErrorMessage = "Enter an amount.")]
    public string Amount { get; set; } = "";

    [StringLength(140, ErrorMessage = "The reference can be at most 140 characters.")]
    public string? Reference { get; set; }

    /// <summary>Posted back from a hidden field so a double click or refresh sends the money only once.</summary>
    public Guid IdempotencyKey { get; set; } = Guid.NewGuid();

    public IReadOnlyList<AccountDto> Accounts { get; set; } = [];
}
