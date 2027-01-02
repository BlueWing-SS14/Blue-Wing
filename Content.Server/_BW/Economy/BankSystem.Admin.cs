using System.Threading.Tasks;
using Content.Shared._BW.Economy;
using Content.Shared.Database;
using Robust.Shared.Console;
using Robust.Shared.Player;

namespace Content.Server._BW.Economy;

public sealed partial class BankSystem
{
    public void GiveMoney(IConsoleShell shell, ICommonSession player, int amount)
    {
        if (!_mind.TryGetMind(player, out var mindId, out _) ||
            !TryComp<BankAccountComponent>(mindId, out var account) ||
            account.AccountId is not { } id)
        {
            shell.WriteError(Loc.GetString("cmd-givemoney-no-account", ("player", player.Name)));
            return;
        }

        Track(GiveMoneyAsync(shell, player, (mindId, account), id, amount));
    }

    private async Task GiveMoneyAsync(
        IConsoleShell shell,
        ICommonSession player,
        Entity<BankAccountComponent> account,
        int id,
        int amount)
    {
        if (await Credit(account, id, amount) is not { } balance)
        {
            shell.WriteError(Loc.GetString("bank-operation-failed"));
            return;
        }

        _adminLog.Add(LogType.AdminCommands,
            LogImpact.High,
            $"{shell.Player?.Name ?? "SERVER"} gave {amount} to bank account {id} of {player.Name}, balance: {balance}");

        shell.WriteLine(Loc.GetString("cmd-givemoney-success",
            ("player", player.Name),
            ("account", FormatAccount(id)),
            ("amount", amount),
            ("balance", balance)));
        _chat.DispatchServerMessage(player, Loc.GetString("bank-money-given", ("amount", amount)));
    }

    private async Task<int?> Credit(Entity<BankAccountComponent> account, int id, int amount)
    {
        if (await _db.DepositToBankAccount(id, amount) is not { } balance)
            return null;

        if (account.Comp.Busy)
            account.Comp.RefreshAfterOperation = true;
        else
            await RefreshAccount(account);

        return balance;
    }
}
