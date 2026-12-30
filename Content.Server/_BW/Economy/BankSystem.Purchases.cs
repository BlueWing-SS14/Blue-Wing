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
        Func<Task<bool>> deliver,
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
        Func<Task<bool>> deliver,
        Action<bool> finished)
    {
        int? balance = null;
        var charged = false;
        var delivered = false;

        try
        {
            balance = await _db.WithdrawFromBankAccount(accountId, price);
            charged = balance != null;

            if (charged)
            {
                try
                {
                    delivered = await deliver();
                }
                catch (Exception e)
                {
                    Log.Warning($"Delivery of {item} failed for account {accountId}: {e}");
                }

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

        if (!charged)
        {
            Notify(user, Loc.GetString("bank-insufficient-funds"), PopupType.SmallCaution);
            Track(RefreshAccount(account));
            return;
        }

        if (!delivered)
        {
            Notify(user, Loc.GetString("bank-operation-failed"), PopupType.SmallCaution);
            Track(RefreshAccount(account));
            return;
        }

        _adminLog.Add(LogType.Economy,
            LogImpact.Low,
            $"{ToPrettyString(user):player} bought {item} for {price} from {ToPrettyString(seller)} with bank account {accountId}, balance: {balance}");
    }

    private async Task<int?> RefundPurchase(int accountId, int price)
    {
        try
        {
            if (await _db.DepositToBankAccount(accountId, price) is { } balance)
                return balance;

            Log.Error($"Could not return {price} to bank account {accountId} after a failed purchase.");
        }
        catch (Exception e)
        {
            Log.Error($"Could not return {price} to bank account {accountId} after a failed purchase: {e}");
        }

        return null;
    }
}
