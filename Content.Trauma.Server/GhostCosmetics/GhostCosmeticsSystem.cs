// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Ghost.Components;
using Content.Trauma.Common.LinkAccount;
using Content.Trauma.Server.LinkAccount;
using Content.Trauma.Shared.GhostCosmetics;
using Robust.Server.Player;
using Robust.Shared.Player;

namespace Content.Trauma.Server.GhostCosmetics;

/// <summary>
/// Saves patrons' ghost cosmetics and puts them on their ghosts.
/// </summary>
public sealed partial class GhostCosmeticsSystem : EntitySystem
{
    [Dependency] private LinkAccountManager _linkAccount = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;

    public override void Initialize()
    {
        SubscribeNetworkEvent<ChangeGhostCosmeticsEvent>(OnChangeCosmetics);
        // Broadcast, the directed GhostComponent event is taken upstream.
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);

        _linkAccount.PatronUpdated += OnPatronUpdated;
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _linkAccount.PatronUpdated -= OnPatronUpdated;
    }

    private void OnChangeCosmetics(ChangeGhostCosmeticsEvent ev, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        if (_linkAccount.GetPatron(session.UserId)?.Tier is not { } tier ||
            !tier.GhostCosmetics && !tier.GhostParticles)
        {
            return;
        }

        var particles = tier.GhostParticles ? Validate(ev.Particles?.Id, GhostCosmeticCategory.Particles) : null;
        var hat = tier.GhostCosmetics ? Validate(ev.Hat?.Id, GhostCosmeticCategory.Hat) : null;
        var mask = tier.GhostCosmetics ? Validate(ev.Mask?.Id, GhostCosmeticCategory.Mask) : null;

        _linkAccount.SetGhostCosmetics(session.UserId, particles?.ID, hat?.ID, mask?.ID);
    }

    private void OnPlayerAttached(PlayerAttachedEvent args)
    {
        if (HasComp<GhostComponent>(args.Entity))
            Apply(args.Entity, _linkAccount.GetPatron(args.Player.UserId));
    }

    private void OnPatronUpdated((NetUserId Id, SharedRMCPatronFull Patron) tuple)
    {
        if (_player.TryGetSessionById(tuple.Id, out var session) &&
            session.AttachedEntity is { } uid &&
            HasComp<GhostComponent>(uid))
        {
            Apply(uid, tuple.Patron);
        }
    }

    private GhostCosmeticPrototype? Validate(string? id, GhostCosmeticCategory category)
    {
        if (string.IsNullOrEmpty(id) ||
            !_prototypes.TryIndex<GhostCosmeticPrototype>(id, out var proto) ||
            proto.Category != category)
        {
            return null;
        }

        return proto;
    }

    private void Apply(EntityUid ghost, SharedRMCPatronFull? patron)
    {
        var tier = patron?.Tier;
        var saved = patron?.GhostCosmetics;

        var particles = tier is { GhostParticles: true } ? Validate(saved?.Particles, GhostCosmeticCategory.Particles) : null;
        var hat = tier is { GhostCosmetics: true } ? Validate(saved?.Hat, GhostCosmeticCategory.Hat) : null;
        var mask = tier is { GhostCosmetics: true } ? Validate(saved?.Mask, GhostCosmeticCategory.Mask) : null;

        if (particles == null && hat == null && mask == null)
        {
            RemCompDeferred<GhostCosmeticsComponent>(ghost);
            return;
        }

        var comp = EnsureComp<GhostCosmeticsComponent>(ghost);
        comp.Particles = particles?.ID;
        comp.Hat = hat?.ID;
        comp.Mask = mask?.ID;
        Dirty(ghost, comp);
    }
}
