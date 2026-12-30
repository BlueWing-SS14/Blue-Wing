using Content.Server.Administration;
using Content.Server.EUI;
using Content.Shared.Administration;
using Robust.Server.Player;
using Robust.Shared.Console;
using Robust.Shared.Network;

namespace Content.Server._BW.NanoParty;

[AdminCommand(AdminFlags.Admin)]
public sealed partial class NanoPartyCommand : LocalizedCommands
{
    [Dependency] private EuiManager _eui = default!;
    [Dependency] private IPlayerManager _players = default!;

    public override string Command => "nanoparty";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (shell.Player is not { } admin)
        {
            shell.WriteError(Loc.GetString("shell-cannot-run-command-from-server"));
            return;
        }

        NetUserId? chosen = null;
        if (args.Length > 0)
        {
            if (!_players.TryGetSessionByUsername(args[0], out var player))
            {
                shell.WriteError(Loc.GetString("shell-target-player-does-not-exist"));
                return;
            }

            chosen = player.UserId;
        }

        _eui.OpenEui(new NanoPartyControlEui(chosen), admin);
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length == 1
            ? CompletionResult.FromHintOptions(CompletionHelper.SessionNames(), Loc.GetString("shell-argument-username-hint"))
            : CompletionResult.Empty;
    }
}
