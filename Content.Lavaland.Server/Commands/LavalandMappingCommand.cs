// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Lavaland.Server.Procedural.Systems;
using Content.Server.Administration;
using Content.Lavaland.Shared.Procedural.Prototypes;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Lavaland.Server.Commands;

[AdminCommand(AdminFlags.Mapping)]
public sealed partial class LavalandMappingCommand : IConsoleCommand
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IEntityManager _entityManager = default!;

    public string Command => "mappinglavaland";

    public string Description => Loc.GetString("cmd-mappinglavaland-desc");

    public string Help => Loc.GetString("cmd-mappinglavaland-help");

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        LavalandMapPrototype? lavalandProto;
        int? lavalandSeed = null;

        switch (args.Length)
        {
            case 0:
                shell.WriteLine(Loc.GetString("cmd-mappinglavaland-arg-missing"));
                shell.WriteLine(Help);
                return;
            case 1:
                if (!_proto.TryIndex(args[0], out lavalandProto))
                {
                    shell.WriteLine(Loc.GetString("cmd-mappinglavaland-invalid-prototype"));
                    return;
                }
                break;
            case 2:
                if (!_proto.TryIndex(args[0], out lavalandProto))
                {
                    shell.WriteLine(Loc.GetString("cmd-mappinglavaland-invalid-prototype"));
                    return;
                }

                if (!ushort.TryParse(args[1], out var targetId))
                {
                    shell.WriteLine(Loc.GetString("shell-argument-must-be-number"));
                    return;
                }
                lavalandSeed = targetId;
                break;
            default:
                shell.WriteLine(Loc.GetString("cmd-playerpanel-invalid-arguments"));
                shell.WriteLine(Help);
                return;
        }
        var lavalandSys = _entityManager.System<LavalandSystem>();

        if (lavalandSys.GetPreloaderEntity() == null)
            lavalandSys.EnsurePreloaderMap();

        if (!lavalandSys.SetupLavalandPlanet(lavalandProto, out var lavaland, lavalandSeed) || lavaland == null)
            shell.WriteLine(Loc.GetString("cmd-mappinglavaland-failed"));
        else
            shell.WriteLine(Loc.GetString("cmd-mappinglavaland-success", ("map", _entityManager.ToPrettyString(lavaland.Value.Owner))));
    }
}
