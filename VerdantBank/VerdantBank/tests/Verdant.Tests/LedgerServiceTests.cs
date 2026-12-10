using Verdant.Api.Ledger;
using Verdant.Contracts;

namespace Verdant.Tests;

public class LedgerServiceTests
{
    private static (LedgerService Ledger, AccountDto A, AccountDto B) Setup(long fundA = 10_000)
    {
        var ledger = new LedgerService();
        var a = ledger.OpenAccount(new OpenAccountRequest("Alice", AccountType.Current));
        var b = ledger.OpenAccount(new OpenAccountRequest("Bob", AccountType.Current));
        if (fundA > 0)
        {
            ledger.Deposit(a.Id, new DepositRequest(fundA, "Funding"));
        }

        return (ledger, a, b);
    }

    [Fact]
    public void New_account_starts_with_zero_balance()
    {
        var (ledger, a, _) = Setup(fundA: 0);

        Assert.Equal(0, ledger.GetAccount(a.Id).BalanceMinor);
    }

    [Fact]
    public void Deposit_increases_balance()
    {
        var (ledger, a, _) = Setup(fundA: 2_500);

        Assert.Equal(2_500, ledger.GetAccount(a.Id).BalanceMinor);
    }

    [Fact]
    public void Transfer_moves_money_and_ledger_stays_balanced()
    {
        var (ledger, a, b) = Setup(10_000);

        ledger.Transfer(new TransferRequest(a.Id, b.Id, 3_000, "Lunch"));

        Assert.Equal(7_000, ledger.GetAccount(a.Id).BalanceMinor);
        Assert.Equal(3_000, ledger.GetAccount(b.Id).BalanceMinor);
        Assert.Equal(0, ledger.TrialBalanceMinor());
    }

    [Fact]
    public void Transfer_posts_one_debit_and_one_credit_of_equal_amount()
    {
        var (ledger, a, b) = Setup(10_000);

        var result = ledger.Transfer(new TransferRequest(a.Id, b.Id, 1_234, "Check"));

        var debit = ledger.GetEntries(a.Id).First(e => e.TransferId == result.TransferId);
        var credit = ledger.GetEntries(b.Id).First(e => e.TransferId == result.TransferId);
        Assert.Equal(EntryDirection.Debit, debit.Direction);
        Assert.Equal(EntryDirection.Credit, credit.Direction);
        Assert.Equal(1_234, debit.AmountMinor);
        Assert.Equal(debit.AmountMinor, credit.AmountMinor);
    }

    [Fact]
    public void Insufficient_funds_is_rejected_and_changes_nothing()
    {
        var (ledger, a, b) = Setup(1_000);

        var ex = Assert.Throws<LedgerException>(() =>
            ledger.Transfer(new TransferRequest(a.Id, b.Id, 1_001, "Too much")));

        Assert.Equal("insufficient_funds", ex.Code);
        Assert.Equal(1_000, ledger.GetAccount(a.Id).BalanceMinor);
        Assert.Equal(0, ledger.GetAccount(b.Id).BalanceMinor);
        Assert.Equal(0, ledger.TrialBalanceMinor());
    }

    [Fact]
    public void Same_idempotency_key_executes_only_once()
    {
        var (ledger, a, b) = Setup(10_000);
        var request = new TransferRequest(a.Id, b.Id, 500, "Once");

        var first = ledger.Transfer(request, "key-1");
        var second = ledger.Transfer(request, "key-1");

        Assert.Equal(first.TransferId, second.TransferId);
        Assert.Equal(9_500, ledger.GetAccount(a.Id).BalanceMinor);
        Assert.Equal(500, ledger.GetAccount(b.Id).BalanceMinor);
    }

    [Fact]
    public void Idempotency_key_reused_for_a_different_transfer_is_rejected()
    {
        var (ledger, a, b) = Setup(10_000);
        ledger.Transfer(new TransferRequest(a.Id, b.Id, 500, "One"), "key-2");

        var ex = Assert.Throws<LedgerException>(() =>
            ledger.Transfer(new TransferRequest(a.Id, b.Id, 700, "Two"), "key-2"));

        Assert.Equal("idempotency_key_reused", ex.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-5_000)]
    public void Non_positive_amounts_are_rejected(long amount)
    {
        var (ledger, a, b) = Setup(10_000);

        var ex = Assert.Throws<LedgerException>(() =>
            ledger.Transfer(new TransferRequest(a.Id, b.Id, amount, "Bad")));

        Assert.Equal("invalid_amount", ex.Code);
    }

    [Fact]
    public void Transfer_to_the_same_account_is_rejected()
    {
        var (ledger, a, _) = Setup(10_000);

        var ex = Assert.Throws<LedgerException>(() =>
            ledger.Transfer(new TransferRequest(a.Id, a.Id, 100, "Loop")));

        Assert.Equal("same_account", ex.Code);
    }

    [Fact]
    public void Unknown_account_is_rejected()
    {
        var (ledger, a, _) = Setup(10_000);

        var ex = Assert.Throws<LedgerException>(() =>
            ledger.Transfer(new TransferRequest(a.Id, Guid.NewGuid(), 100, "Nowhere")));

        Assert.Equal("account_not_found", ex.Code);
    }

    [Fact]
    public void Settlement_account_cannot_be_used_by_customers()
    {
        var (ledger, a, _) = Setup(10_000);

        var ex = Assert.Throws<LedgerException>(() =>
            ledger.Transfer(new TransferRequest(LedgerService.SettlementAccountId, a.Id, 100, "Free money")));

        Assert.Equal("account_not_found", ex.Code);
    }

    [Fact]
    public void Concurrent_transfers_never_overdraw_the_account()
    {
        var (ledger, a, b) = Setup(1_000);
        var succeeded = 0;

        Parallel.For(0, 100, _ =>
        {
            try
            {
                ledger.Transfer(new TransferRequest(a.Id, b.Id, 100, "Race"));
                Interlocked.Increment(ref succeeded);
            }
            catch (LedgerException)
            {
                // expected once the account is empty
            }
        });

        Assert.Equal(10, succeeded);
        Assert.Equal(0, ledger.GetAccount(a.Id).BalanceMinor);
        Assert.Equal(1_000, ledger.GetAccount(b.Id).BalanceMinor);
        Assert.Equal(0, ledger.TrialBalanceMinor());
    }

    [Fact]
    public void Entries_are_returned_newest_first()
    {
        var (ledger, a, b) = Setup(10_000);
        ledger.Transfer(new TransferRequest(a.Id, b.Id, 100, "First"));
        ledger.Transfer(new TransferRequest(a.Id, b.Id, 200, "Second"));

        var entries = ledger.GetEntries(a.Id);

        Assert.Equal("Second", entries[0].Reference);
        Assert.Equal("First", entries[1].Reference);
    }

    [Fact]
    public void Blank_owner_name_is_rejected()
    {
        var ledger = new LedgerService();

        var ex = Assert.Throws<LedgerException>(() =>
            ledger.OpenAccount(new OpenAccountRequest("   ", AccountType.Savings)));

        Assert.Equal("invalid_owner", ex.Code);
    }
}
