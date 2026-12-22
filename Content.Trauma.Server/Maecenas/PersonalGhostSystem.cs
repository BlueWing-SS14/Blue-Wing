// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.Players.PlayTimeTracking;
using Content.Shared.Ghost.Components;
using Content.Shared.Roles;
using Content.Trauma.Common.LinkAccount;
using Content.Trauma.Common.Patrons;
using Content.Trauma.Server.LinkAccount;
using Content.Trauma.Shared.Maecenas;
using Robust.Server.Player;
using Robust.Shared.Player;

namespace Content.Trauma.Server.Maecenas;

/// <summary>
/// Gives ghosts and admin ghosts their player's personal, tier or playtime ghost sprite.
/// </summary>
public sealed partial class PersonalGhostSystem : EntitySystem
{
    [Dependency] private LinkAccountManager _linkAccount = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private PlayTimeTrackingManager _playTime = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;

    public override void Initialize()
    {
        // Broadcast, the directed GhostComponent event is taken upstream.
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
        SubscribeNetworkEvent<ChangePersonalGhostEvent>(OnChangePersonalGhost);

        _linkAccount.PatronUpdated += OnPatronUpdated;
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _linkAccount.PatronUpdated -= OnPatronUpdated;
    }

    private void OnPlayerAttached(PlayerAttachedEvent args)
    {
        if (HasComp<GhostComponent>(args.Entity))
            Apply(args.Entity, args.Player);
    }

    private void OnPatronUpdated((NetUserId Id, SharedRMCPatronFull Patron) tuple)
    {
        if (_player.TryGetSessionById(tuple.Id, out var session) &&
            session.AttachedEntity is { } uid &&
            HasComp<GhostComponent>(uid))
        {
            Apply(uid, session);
        }
    }

    private void OnChangePersonalGhost(ChangePersonalGhostEvent ev, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        var ghosts = GetAvailableGhosts(session);
        if (ghosts.Count == 0)
            return;

        if (ev.Ghost is not { } id)
        {
            _linkAccount.SetPersonalGhost(session.UserId, MaecenasPersonal.DefaultGhost);
            return;
        }

        if (ghosts.Exists(ghost => ghost.ID == id.Id))
            _linkAccount.SetPersonalGhost(session.UserId, id.Id);
    }

    public List<PersonalGhostPrototype> GetAvailableGhosts(ICommonSession session)
    {
        return MaecenasPersonal.GetAvailableGhosts(_prototypes, session.Name, GetTiers(session), ghost => RequirementsMet(session, ghost));
    }

    private void Apply(EntityUid ghost, ICommonSession session)
    {
        var selection = _linkAccount.GetPatron(session.UserId)?.PersonalGhost;
        if (MaecenasPersonal.ResolveGhost(_prototypes, session.Name, GetTiers(session), selection, ghost => RequirementsMet(session, ghost)) is not { } personal)
        {
            RemCompDeferred<PersonalGhostComponent>(ghost);
            return;
        }

        var comp = EnsureComp<PersonalGhostComponent>(ghost);
        if (comp.Ghost == personal.ID)
            return;

        comp.Ghost = personal.ID;
        Dirty(ghost, comp);
    }

    private bool RequirementsMet(ICommonSession session, PersonalGhostPrototype ghost)
    {
        return _playTime.TryGetTrackerTimes(session, out var times) &&
               JobRequirements.TryRequirementsMet(ghost.Requirements, times, out _, EntityManager, _prototypes, null);
    }

    private List<ProtoId<PatronTierPrototype>> GetTiers(ICommonSession session)
    {
        return _linkAccount.GetPatronTiers(session.UserId)
            .Select(tier => new ProtoId<PatronTierPrototype>(tier.ID))
            .ToList();
    }
}
