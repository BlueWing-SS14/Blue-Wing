using System.Threading.Tasks;
using Content.Server.GameTicking;
using Content.Shared._BW.Economy;
using Content.Shared.CCVar;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Content.Shared.Popups;
using Robust.Shared.Network;

namespace Content.Server._BW.Economy;

public sealed partial class BankSystem
{
    // One per player, not per character, otherwise a respawn would bring free money.
    private readonly Dictionary<NetUserId, (int Account, int Amount)> _advances = new();

    private void InitializeAdvance()
    {
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _advances.Clear());
    }

    private int GetAdvance(BankAccountComponent account)
    {
        return _advances.TryGetValue(account.UserId, out var advance) && advance.Account == account.AccountId
            ? advance.Amount
            : 0;
    }

    /// <summary>
    /// The advance can be spent, but can't leave the account as cash or a transfer.
    /// </summary>
    private bool KeepsAdvance(EntityUid user, Entity<BankAccountComponent> account, int total)
    {
        var advance = GetAdvance(account);
        if (advance == 0 || account.Comp.Balance - total >= advance)
            return true;

        EndOperation(account, null);
        Notify(user, Loc.GetString("bank-insufficient-funds"), PopupType.SmallCaution);
        Track(RefreshAccount(account));
        return false;
    }

    private async Task PayAdvance(Entity<BankAccountComponent> account)
    {
        if (_ticker.RunLevel != GameRunLevel.InRound ||
            TerminatingOrDeleted(account) ||
            GetSalary(account) <= 0 ||
            await _db.GetOrCreateBankAccount(account.Comp.UserId, account.Comp.CharacterSlot) is not { } record)
        {
            return;
        }

        var user = account.Comp.UserId;
        var id = record.Id;
        var amount = _cfg.GetCVar(BWCVars.BankAdvance) - record.Balance;
        if (!BankLimits.IsValidAmount(amount) || !_advances.TryAdd(user, (id, amount)))
            return;

        if (await Credit(account, id, amount) == null)
        {
            _advances.Remove(user);
            return;
        }

        _adminLog.Add(LogType.Economy,
            LogImpact.Low,
            $"Paid an advance of {amount} to bank account {id} of {user}");

        if (_player.TryGetSessionById(user, out var session))
            _chat.DispatchServerMessage(session, Loc.GetString("bank-advance", ("amount", amount)));
    }
}
