// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.Administration;
using Content.Shared.Administration;
using Content.Trauma.Common.Patrons;
using Content.Trauma.Server.LinkAccount;
using Robust.Shared.Console;
using Robust.Shared.Player;

namespace Content.Trauma.Server.Patrons;

[AdminCommand(AdminFlags.Host)]
public sealed partial class PatronTestSetCommand : LocalizedCommands
{
    [Dependency] private LinkAccountManager _linkAccount = default!;
    [Dependency] private ISharedPlayerManager _playerManager = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;

    public override string Command => "patrontest:set";

    public override string Description => "Temporarily assign a patron tier to a player for testing, without touching the database.";

    public override string Help => "Usage: patrontest:set <player> <tier|clear>\n" +
                                   "Example: patrontest:set \"John Doe\" Maecenas3\n" +
                                   "Example: patrontest:set username clear";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 2)
        {
            shell.WriteError(Help);
            return;
        }

        var targetSession = _playerManager.Sessions.FirstOrDefault(session => session.Name.Equals(args[0], StringComparison.OrdinalIgnoreCase));
        if (targetSession == null)
        {
            shell.WriteError($"Player '{args[0]}' not found.");
            return;
        }

        var tierId = args[1];
        if (tierId.Equals("clear", StringComparison.OrdinalIgnoreCase))
        {
            _linkAccount.AssignFauxPatron(targetSession.UserId, null);
            _linkAccount.RefreshPatron(targetSession);
            shell.WriteLine($"Faux patron cleared for {targetSession.Name}.");
            return;
        }

        if (!_prototypes.HasIndex<PatronTierPrototype>(tierId))
        {
            shell.WriteError($"Tier '{tierId}' not found.");
            return;
        }

        _linkAccount.AssignFauxPatron(targetSession.UserId, tierId);
        _linkAccount.RefreshPatron(targetSession);
        shell.WriteLine($"Faux patron tier '{tierId}' assigned to {targetSession.Name}.");
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length switch
        {
            1 => CompletionResult.FromHintOptions(_playerManager.Sessions.Select(s => s.Name), "<player>"),
            2 => CompletionResult.FromHintOptions(_prototypes.EnumeratePrototypes<PatronTierPrototype>().Select(t => t.ID).Append("clear"), "<tier|clear>"),
            _ => CompletionResult.Empty,
        };
    }
}

[AdminCommand(AdminFlags.Host)]
public sealed partial class PatronTestListCommand : LocalizedCommands
{
    [Dependency] private LinkAccountManager _linkAccount = default!;
    [Dependency] private ISharedPlayerManager _playerManager = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;

    public override string Command => "patrontest:list";

    public override string Description => "List all patron tiers and faux tier assignments.";

    public override string Help => "Usage: patrontest:list";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var assignments = _linkAccount.GetAllFauxPatronAssignments();

        foreach (var tier in _prototypes.EnumeratePrototypes<PatronTierPrototype>().OrderBy(t => t.Priority))
        {
            shell.WriteLine($"[{tier.ID}] {Loc.GetString(tier.Name)} (db id {tier.DatabaseId}, priority {tier.Priority})");
            shell.WriteLine($"  Icon: {tier.Icon?.Id ?? "None"} | OOC icon tiers: {string.Join(", ", tier.OocIconTiers)}");
            shell.WriteLine($"  Credits: {tier.ShowOnCredits} | Ghost Color: {tier.GhostColor}");
            shell.WriteLine($"  Ghost Cosmetics: {tier.GhostCosmetics} | Ghost Effects: {tier.GhostParticles}");
            shell.WriteLine($"  Lobby Message: {tier.LobbyMessage} | Shoutout: {tier.RoundEndShoutout}");

            var assigned = assignments.Where(kvp => kvp.Value == tier.ID).ToList();
            if (assigned.Count > 0)
            {
                shell.WriteLine("  Faux assigned to:");
                foreach (var (userId, _) in assigned)
                {
                    var playerName = _playerManager.TryGetSessionById(userId, out var session) ? session.Name : "Unknown";
                    shell.WriteLine($"    - {playerName}");
                }
            }

            shell.WriteLine("");
        }
    }
}
