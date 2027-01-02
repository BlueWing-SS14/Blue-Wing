using Content.Server.Administration;
using Content.Shared._BW.Economy;
using Content.Shared.Administration;
using Robust.Server.Player;
using Robust.Shared.Console;

namespace Content.Server._BW.Economy;

[AdminCommand(AdminFlags.Host)]
public sealed partial class GiveMoneyCommand : LocalizedEntityCommands
{
    [Dependency] private BankSystem _bank = default!;
    [Dependency] private IPlayerManager _players = default!;

    public override string Command => "givemoney";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 2)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number"));
            return;
        }

        if (!_players.TryGetSessionByUsername(args[0], out var player))
        {
            shell.WriteError(Loc.GetString("shell-target-player-does-not-exist"));
            return;
        }

        if (!int.TryParse(args[1], out var amount) || !BankLimits.IsValidAmount(amount))
        {
            shell.WriteError(Loc.GetString("shell-argument-number-must-be-between",
                ("index", 2),
                ("lower", 1),
                ("upper", BankLimits.MaxBalance)));
            return;
        }

        _bank.GiveMoney(shell, player, amount);
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length switch
        {
            1 => CompletionResult.FromHintOptions(CompletionHelper.SessionNames(), Loc.GetString("shell-argument-username-hint")),
            2 => CompletionResult.FromHint(Loc.GetString("cmd-givemoney-hint-amount")),
            _ => CompletionResult.Empty,
        };
    }
}
