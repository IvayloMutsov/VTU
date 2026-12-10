namespace Verdant.Contracts;

/// <summary>All money amounts are whole minor units (cents) stored in a long. Never floating point.</summary>
public sealed record OpenAccountRequest(string OwnerName, AccountType Type, string Currency = "EUR");

public sealed record AccountDto(
    Guid Id,
    string Iban,
    string OwnerName,
    AccountType Type,
    string Currency,
    long BalanceMinor);

public sealed record DepositRequest(long AmountMinor, string? Reference);

public sealed record TransferRequest(
    Guid FromAccountId,
    Guid ToAccountId,
    long AmountMinor,
    string? Reference);

public sealed record TransferResultDto(
    Guid TransferId,
    TransferStatus Status,
    DateTimeOffset CreatedAt,
    long AmountMinor,
    string Reference);

public sealed record LedgerEntryDto(
    Guid Id,
    Guid TransferId,
    Guid AccountId,
    EntryDirection Direction,
    long AmountMinor,
    DateTimeOffset PostedAt,
    string Reference);

public sealed record ApiError(string Code, string Message);
