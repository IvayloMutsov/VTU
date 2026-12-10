using Verdant.Contracts;

namespace Verdant.Api.Ledger;

public static class DemoData
{
    public static void Seed(LedgerService ledger)
    {
        var maria = ledger.OpenAccount(new OpenAccountRequest("Maria Ivanova", AccountType.Current));
        var georgi = ledger.OpenAccount(new OpenAccountRequest("Georgi Dimitrov", AccountType.Current));
        var savings = ledger.OpenAccount(new OpenAccountRequest("Maria Ivanova", AccountType.Savings));

        ledger.Deposit(maria.Id, new DepositRequest(250_000, "Salary"));
        ledger.Deposit(georgi.Id, new DepositRequest(80_000, "Opening balance"));
        ledger.Transfer(new TransferRequest(maria.Id, georgi.Id, 12_000, "Rent share"), "seed-rent-share");
        ledger.Transfer(new TransferRequest(maria.Id, savings.Id, 50_000, "Monthly savings"), "seed-monthly-savings");
    }
}
