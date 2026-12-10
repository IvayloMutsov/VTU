using Verdant.Contracts;

namespace Verdant.Api.Ledger;

/// <summary>
/// Stage 1-2 ledger: in-memory, double-entry, thread-safe.
/// Every transfer writes exactly two entries (a debit and a credit of the same amount),
/// so the sum of every account balance is always zero. A balance is never stored; it is recomputed from entries.
/// Convention: balance = credits - debits. The settlement account funds sandbox deposits and therefore runs negative.
/// </summary>
public sealed class LedgerService
{
    public const string SupportedCurrency = "EUR";
    public const long MaxTransferMinor = 1_000_000_000; // 10 million EUR
    public const int MaxReferenceLength = 140;
    public const int MaxIdempotencyKeyLength = 100;

    public static readonly Guid SettlementAccountId = new("00000000-0000-0000-0000-000000000001");

    private readonly object _gate = new();
    private readonly TimeProvider _time;
    private readonly Dictionary<Guid, Account> _accounts = new();
    private readonly Dictionary<Guid, List<LedgerEntry>> _entries = new();
    private readonly Dictionary<string, (TransferRequest Request, TransferResultDto Result)> _idempotency = new();
    private int _sequence;

    public LedgerService(TimeProvider? time = null)
    {
        _time = time ?? TimeProvider.System;

        var settlement = new Account(
            SettlementAccountId,
            Iban.Generate(++_sequence),
            "Verdant Settlement",
            AccountType.Current,
            SupportedCurrency,
            IsSystem: true);

        _accounts[settlement.Id] = settlement;
        _entries[settlement.Id] = [];
    }

    public AccountDto OpenAccount(OpenAccountRequest request)
    {
        var owner = request.OwnerName?.Trim();
        if (string.IsNullOrWhiteSpace(owner) || owner.Length > 80)
        {
            throw new LedgerException("invalid_owner", "Owner name is required and can be at most 80 characters.");
        }

        if (!string.Equals(request.Currency, SupportedCurrency, StringComparison.OrdinalIgnoreCase))
        {
            throw new LedgerException("unsupported_currency", $"Only {SupportedCurrency} accounts are supported.");
        }

        lock (_gate)
        {
            var account = new Account(
                Guid.NewGuid(),
                Iban.Generate(++_sequence),
                owner,
                request.Type,
                SupportedCurrency,
                IsSystem: false);

            _accounts[account.Id] = account;
            _entries[account.Id] = [];
            return ToDto(account);
        }
    }

    public IReadOnlyList<AccountDto> ListAccounts()
    {
        lock (_gate)
        {
            return _accounts.Values
                .Where(a => !a.IsSystem)
                .OrderBy(a => a.OwnerName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(a => a.Iban, StringComparer.Ordinal)
                .Select(ToDto)
                .ToList();
        }
    }

    public AccountDto GetAccount(Guid accountId)
    {
        lock (_gate)
        {
            return ToDto(RequireCustomerAccount(accountId));
        }
    }

    /// <summary>Entries for one account, newest first.</summary>
    public IReadOnlyList<LedgerEntryDto> GetEntries(Guid accountId)
    {
        lock (_gate)
        {
            RequireCustomerAccount(accountId);
            var list = _entries[accountId];
            var result = new List<LedgerEntryDto>(list.Count);
            for (var i = list.Count - 1; i >= 0; i--)
            {
                result.Add(ToDto(list[i]));
            }

            return result;
        }
    }

    /// <summary>Sandbox top-up: money enters from the settlement account.</summary>
    public TransferResultDto Deposit(Guid accountId, DepositRequest request)
    {
        ValidateAmount(request.AmountMinor);
        var reference = NormalizeReference(request.Reference, "Sandbox deposit");

        lock (_gate)
        {
            RequireCustomerAccount(accountId);
            return Post(SettlementAccountId, accountId, request.AmountMinor, reference);
        }
    }

    public TransferResultDto Transfer(TransferRequest request, string? idempotencyKey = null)
    {
        if (idempotencyKey is { Length: > MaxIdempotencyKeyLength })
        {
            throw new LedgerException("invalid_idempotency_key", $"Idempotency key can be at most {MaxIdempotencyKeyLength} characters.");
        }

        ValidateAmount(request.AmountMinor);
        var reference = NormalizeReference(request.Reference, "Transfer");

        lock (_gate)
        {
            if (!string.IsNullOrEmpty(idempotencyKey) && _idempotency.TryGetValue(idempotencyKey, out var previous))
            {
                if (previous.Request != request)
                {
                    throw new LedgerException("idempotency_key_reused", "This idempotency key was already used for a different transfer.");
                }

                return previous.Result;
            }

            if (request.FromAccountId == request.ToAccountId)
            {
                throw new LedgerException("same_account", "Choose two different accounts.");
            }

            RequireCustomerAccount(request.FromAccountId);
            RequireCustomerAccount(request.ToAccountId);

            if (BalanceOf(request.FromAccountId) < request.AmountMinor)
            {
                throw new LedgerException("insufficient_funds", "The sending account does not have enough funds.");
            }

            var result = Post(request.FromAccountId, request.ToAccountId, request.AmountMinor, reference);

            if (!string.IsNullOrEmpty(idempotencyKey))
            {
                _idempotency[idempotencyKey] = (request, result);
            }

            return result;
        }
    }

    /// <summary>Sum of every account balance. In a correct double-entry ledger this is always zero.</summary>
    public long TrialBalanceMinor()
    {
        lock (_gate)
        {
            long sum = 0;
            foreach (var id in _accounts.Keys)
            {
                sum += BalanceOf(id);
            }

            return sum;
        }
    }

    // ---- internals (callers must hold _gate) ----

    private TransferResultDto Post(Guid from, Guid to, long amount, string reference)
    {
        var now = _time.GetUtcNow();
        var transferId = Guid.NewGuid();

        _entries[from].Add(new LedgerEntry(Guid.NewGuid(), transferId, from, EntryDirection.Debit, amount, now, reference));
        _entries[to].Add(new LedgerEntry(Guid.NewGuid(), transferId, to, EntryDirection.Credit, amount, now, reference));

        return new TransferResultDto(transferId, TransferStatus.Completed, now, amount, reference);
    }

    private Account RequireCustomerAccount(Guid id)
    {
        if (!_accounts.TryGetValue(id, out var account) || account.IsSystem)
        {
            throw new LedgerException("account_not_found", "Account not found.");
        }

        return account;
    }

    private long BalanceOf(Guid accountId)
    {
        long balance = 0;
        foreach (var entry in _entries[accountId])
        {
            balance += entry.Direction == EntryDirection.Credit ? entry.AmountMinor : -entry.AmountMinor;
        }

        return balance;
    }

    private AccountDto ToDto(Account a) =>
        new(a.Id, a.Iban, a.OwnerName, a.Type, a.Currency, BalanceOf(a.Id));

    private static LedgerEntryDto ToDto(LedgerEntry e) =>
        new(e.Id, e.TransferId, e.AccountId, e.Direction, e.AmountMinor, e.PostedAt, e.Reference);

    private static void ValidateAmount(long amountMinor)
    {
        if (amountMinor <= 0)
        {
            throw new LedgerException("invalid_amount", "Amount must be greater than zero.");
        }

        if (amountMinor > MaxTransferMinor)
        {
            throw new LedgerException("amount_too_large", "Amount exceeds the maximum allowed for a single transfer.");
        }
    }

    private static string NormalizeReference(string? reference, string fallback)
    {
        var trimmed = reference?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return fallback;
        }

        if (trimmed.Length > MaxReferenceLength)
        {
            throw new LedgerException("invalid_reference", $"Reference can be at most {MaxReferenceLength} characters.");
        }

        return trimmed;
    }
}
