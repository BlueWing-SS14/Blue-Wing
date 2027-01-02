using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using Content.Server.Database;
using Content.Shared._BW.Economy;
using Content.Shared.Database;
using Content.Shared.Mind;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Robust.Shared.Map;

namespace Content.Server._BW.Economy;

public sealed partial class BankSystem
{
    public bool TryDeposit(EntityUid user, EntityUid terminal, EntityUid cash, int? amount = null)
    {
        if (!IsCash(cash, out var stack))
        {
            Notify(user, Loc.GetString("bank-no-cash"), PopupType.SmallCaution);
            return false;
        }

        var count = amount ?? stack.Count;
        if (count > stack.Count)
        {
            Notify(user, Loc.GetString("bank-not-enough-cash"), PopupType.SmallCaution);
            return false;
        }

        if (!TryBeginOperation(user, count, out var account, out var accountId))
            return false;

        if (!_stack.TryUse((cash, stack), count))
        {
            EndOperation(account, null);
            return false;
        }

        Track(DepositAsync(account, accountId, user, terminal, count));
        return true;
    }

    public bool TryDepositHeld(EntityUid user, EntityUid terminal, int amount)
    {
        foreach (var held in _hands.EnumerateHeld(user))
        {
            if (IsCash(held, out _))
                return TryDeposit(user, terminal, held, amount);
        }

        Notify(user, Loc.GetString("bank-no-cash"), PopupType.SmallCaution);
        return false;
    }

    public bool TryWithdraw(EntityUid user, EntityUid terminal, int amount)
    {
        if (!TryBeginOperation(user, amount, out var account, out var accountId) ||
            !KeepsAdvance(user, account, amount + Tariff.GetFee(BankOperation.Withdraw, amount)))
        {
            return false;
        }

        Track(WithdrawAsync(account, accountId, user, terminal, amount));
        return true;
    }

    public bool TryTransfer(EntityUid user, int targetAccount, int amount)
    {
        if (!TryBeginOperation(user, amount, out var account, out var accountId))
            return false;

        if (targetAccount == accountId)
        {
            EndOperation(account, null);
            Notify(user, Loc.GetString("bank-transfer-self"), PopupType.SmallCaution);
            return false;
        }

        if (!KeepsAdvance(user, account, amount + Tariff.GetFee(BankOperation.Transfer, amount, IsWar())))
            return false;

        Track(TransferAsync(account, accountId, user, targetAccount, amount));
        return true;
    }

    private bool IsCash(EntityUid uid, [NotNullWhen(true)] out StackComponent? stack)
    {
        stack = null;

        return !TerminatingOrDeleted(uid) &&
               !EntityManager.IsQueuedForDeletion(uid) &&
               TryComp(uid, out stack) &&
               stack.StackTypeId == BankCurrency.Stack &&
               !stack.Unlimited &&
               stack.Count > 0;
    }

    private async Task DepositAsync(
        Entity<BankAccountComponent> account,
        int accountId,
        EntityUid user,
        EntityUid terminal,
        int amount)
    {
        int? balance = null;

        try
        {
            balance = await _db.DepositToBankAccount(accountId, amount);
        }
        finally
        {
            EndOperation(account, balance);

            if (balance == null)
            {
                Notify(user, Loc.GetString("bank-operation-failed"), PopupType.SmallCaution);

                if (!TrySpawnCash(user, terminal, amount))
                    Log.Error($"Could not return {amount} in cash after a failed deposit to bank account {accountId}.");
            }
        }

        if (balance is not { } total)
            return;

        _adminLog.Add(LogType.Economy,
            LogImpact.Low,
            $"{ToPrettyString(user):player} deposited {amount} in cash to bank account {accountId}, balance: {total}");
        Notify(user, Loc.GetString("bank-deposit-success", ("amount", amount)));

        if (TryComp<BankAtmComponent>(terminal, out var atm))
            _audio.PlayPvs(atm.DepositSound, terminal);
    }

    private async Task WithdrawAsync(
        Entity<BankAccountComponent> account,
        int accountId,
        EntityUid user,
        EntityUid terminal,
        int amount)
    {
        int? balance = null;
        var fee = Tariff.GetFee(BankOperation.Withdraw, amount);

        try
        {
            balance = await _db.WithdrawFromBankAccount(accountId, amount + fee);
        }
        catch
        {
            Notify(user, Loc.GetString("bank-operation-failed"), PopupType.SmallCaution);
            throw;
        }
        finally
        {
            EndOperation(account, balance);
        }

        if (balance is not { } total)
        {
            Notify(user, Loc.GetString("bank-insufficient-funds"), PopupType.SmallCaution);
            Track(RefreshAccount(account));
            return;
        }

        if (!TrySpawnCash(user, terminal, amount))
        {
            if (await _db.DepositToBankAccount(accountId, amount + fee) == null)
                Log.Error($"Could not return {amount + fee} to bank account {accountId} after a failed withdrawal.");

            return;
        }

        _adminLog.Add(LogType.Economy,
            LogImpact.Low,
            $"{ToPrettyString(user):player} withdrew {amount} in cash from bank account {accountId}, fee: {fee}, balance: {total}");
        Notify(user, Loc.GetString("bank-withdraw-success", ("amount", amount), ("fee", fee)));

        if (TryComp<BankAtmComponent>(terminal, out var atm))
            _audio.PlayPvs(atm.WithdrawSound, terminal);
    }

    private async Task TransferAsync(
        Entity<BankAccountComponent> account,
        int accountId,
        EntityUid user,
        int targetAccount,
        int amount)
    {
        int? balance = null;
        BankTransferResult result;
        var fee = Tariff.GetFee(BankOperation.Transfer, amount, IsWar());

        try
        {
            result = await _db.GetBankAccountOwner(targetAccount) == account.Comp.UserId
                ? new BankTransferResult(BankTransferStatus.SameOwner)
                : await _db.TransferBankBalance(accountId, targetAccount, amount, fee);

            if (result.Status == BankTransferStatus.Success)
                balance = result.SourceBalance;
        }
        catch
        {
            Notify(user, Loc.GetString("bank-operation-failed"), PopupType.SmallCaution);
            throw;
        }
        finally
        {
            EndOperation(account, balance);
        }

        if (result.Status != BankTransferStatus.Success)
        {
            var message = result.Status switch
            {
                BankTransferStatus.InsufficientFunds => "bank-insufficient-funds",
                BankTransferStatus.TargetUnavailable => "bank-transfer-unavailable",
                BankTransferStatus.SameOwner => "bank-transfer-own",
                _ => "bank-invalid-amount",
            };

            Notify(user, Loc.GetString(message), PopupType.SmallCaution);
            Track(RefreshAccount(account));
            return;
        }

        _adminLog.Add(LogType.Economy,
            LogImpact.Medium,
            $"{ToPrettyString(user):player} transferred {amount} from bank account {accountId} to {targetAccount}, fee: {fee}, balance: {result.SourceBalance}");
        Notify(user, Loc.GetString("bank-transfer-success", ("amount", amount), ("account", FormatAccount(targetAccount)), ("fee", fee)));

        ReceiveTransfer(targetAccount, accountId, amount);
        await RefreshLobbyBalance(targetAccount);
    }

    private void ReceiveTransfer(int accountId, int sourceAccount, int amount)
    {
        var query = EntityQueryEnumerator<BankAccountComponent, MindComponent>();
        while (query.MoveNext(out var uid, out var account, out var mind))
        {
            if (account.AccountId != accountId)
                continue;

            // The order of database commits can differ from the order of callbacks.
            if (account.Busy)
                account.RefreshAfterOperation = true;
            else
                Track(RefreshAccount((uid, account)));

            if (mind.CurrentEntity is not { } body)
                continue;

            Notify(body,
                Loc.GetString("bank-transfer-received", ("amount", amount), ("account", FormatAccount(sourceAccount))),
                PopupType.Medium);
        }
    }

    private bool TrySpawnCash(EntityUid user, EntityUid terminal, int amount)
    {
        if (IsOnMap(user))
        {
            var cash = _stack.SpawnAtPosition(amount, BankCurrency.Stack, Transform(user).Coordinates);
            _hands.PickupOrDrop(user, cash);
            return true;
        }

        if (!IsOnMap(terminal))
            return false;

        _stack.SpawnNextToOrDrop(amount, BankCurrency.Stack, terminal);
        return true;
    }

    private bool IsOnMap(EntityUid uid)
    {
        return !TerminatingOrDeleted(uid) && Transform(uid).MapID != MapId.Nullspace;
    }

    private static string FormatAccount(int accountId)
    {
        return accountId.ToString("D6");
    }
}
