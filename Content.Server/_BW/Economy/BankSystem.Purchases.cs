using System.Threading.Tasks;
using Content.Shared.Database;
using Content.Shared.Popups;

namespace Content.Server._BW.Economy;

public sealed partial class BankSystem
{
    public void ShowAccount(EntityUid user)
    {
        OpenTerminal(user);
    }

    public bool TryPurchase(
        EntityUid user,
        EntityUid seller,
        string item,
        int price,
        Func<bool> deliver,
        Action<bool> finished)
    {
        if (!TryBeginOperation(user, price, out var account, out var accountId))
            return false;

        Track(PurchaseAsync(account, accountId, user, seller, item, price, deliver, finished));
        return true;
    }

    private async Task PurchaseAsync(
        Entity<BankAccountComponent> account,
        int accountId,
        EntityUid user,
        EntityUid seller,
        string item,
        int price,
        Func<bool> deliver,
        Action<bool> finished)
    {
        int? balance = null;
        var delivered = false;

        try
        {
            balance = await _db.WithdrawFromBankAccount(accountId, price);

            if (balance != null)
            {
                delivered = deliver();

                if (!delivered)
                    balance = await RefundPurchase(accountId, price);
            }
        }
        catch
        {
            Notify(user, Loc.GetString("bank-operation-failed"), PopupType.SmallCaution);
            throw;
        }
        finally
        {
            EndOperation(account, balance);
            finished(delivered);
        }

        if (balance is not { } total)
        {
            Notify(user, Loc.GetString("bank-insufficient-funds"), PopupType.SmallCaution);
            Track(RefreshAccount(account));
            return;
        }

        if (!delivered)
        {
            Notify(user, Loc.GetString("bank-operation-failed"), PopupType.SmallCaution);
            return;
        }

        _adminLog.Add(LogType.Economy,
            LogImpact.Low,
            $"{ToPrettyString(user):player} bought {item} for {price} from {ToPrettyString(seller)} with bank account {accountId}, balance: {total}");
    }

    private async Task<int?> RefundPurchase(int accountId, int price)
    {
        var balance = await _db.DepositToBankAccount(accountId, price);

        if (balance == null)
            Log.Error($"Could not return {price} to bank account {accountId} after a failed purchase.");

        return balance;
    }
}
