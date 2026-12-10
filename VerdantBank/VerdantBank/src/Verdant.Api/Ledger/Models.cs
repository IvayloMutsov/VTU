using Verdant.Contracts;

namespace Verdant.Api.Ledger;

public sealed record Account(
    Guid Id,
    string Iban,
    string OwnerName,
    AccountType Type,
    string Currency,
    bool IsSystem);

public sealed record LedgerEntry(
    Guid Id,
    Guid TransferId,
    Guid AccountId,
    EntryDirection Direction,
    long AmountMinor,
    DateTimeOffset PostedAt,
    string Reference);

public sealed class LedgerException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
