using System.Linq;
using Content.Server.Administration.Managers;
using Content.Server.EUI;
using Content.Shared._BW.NanoParty;
using Content.Shared.Administration;
using Content.Server.Administration;
using Content.Shared.Eui;
using JetBrains.Annotations;
using Robust.Server.Player;
using Robust.Shared.Enums;
using Robust.Shared.Network;

namespace Content.Server._BW.NanoParty;

[UsedImplicitly]
public sealed partial class NanoPartyControlEui : BaseEui
{
    [Dependency] private IAdminManager _admin = default!;
    [Dependency] private IEntityManager _entities = default!;
    [Dependency] private IPlayerManager _players = default!;

    private readonly NanoPartySystem _party;
    private readonly NetUserId? _chosen;

    public NanoPartyControlEui(NetUserId? chosen = null)
    {
        IoCManager.InjectDependencies(this);
        _party = _entities.System<NanoPartySystem>();
        _chosen = chosen;
    }

    public override void Opened()
    {
        base.Opened();
        _party.OnShowChanged += StateDirty;
        _admin.OnPermsChanged += OnPermsChanged;
        StateDirty();
    }

    public override void Closed()
    {
        base.Closed();
        _party.OnShowChanged -= StateDirty;
        _admin.OnPermsChanged -= OnPermsChanged;
    }

    private void OnPermsChanged(AdminPermsChangedEventArgs args)
    {
        if (args.Player == Player && !_admin.HasAdminFlag(Player, AdminFlags.Admin))
            Close();
    }

    public override EuiStateBase GetNewState()
    {
        var candidates = _players.Sessions
            .Where(session => session.Status is SessionStatus.InGame or SessionStatus.Connected)
            .Select(session => new NanoPartyCandidate(
                session.UserId,
                session.Name,
                _party.GetCharacterName(session),
                _party.GetCandidateStatus(session)))
            .OrderBy(candidate => candidate.Character)
            .ToList();
        return new NanoPartyControlState(candidates, _chosen);
    }

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);

        if (!_admin.HasAdminFlag(Player, AdminFlags.Admin))
            return;

        switch (msg)
        {
            case NanoPartyControlRefreshMessage:
                StateDirty();
                break;
            case NanoPartyControlStopMessage:
                _party.Stop(Player);
                break;
            case NanoPartyControlStartMessage start:
                var started = _party.TryStart(Player, start.Users, start.Tests, start.Conditions, out var error);
                SendMessage(new NanoPartyControlReplyMessage(error ?? Loc.GetString("nanoparty-control-started"), !started));
                break;
        }
    }
}
