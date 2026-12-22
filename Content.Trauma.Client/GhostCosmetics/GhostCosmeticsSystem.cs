// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Client.GhostTrail;
using Robust.Client.Graphics;
using Content.Trauma.Shared.GhostCosmetics;

namespace Content.Trauma.Client.GhostCosmetics;

/// <summary>
/// Draws ghost hats and masks as sprite layers and gives the ghost its trail.
/// </summary>
public sealed partial class GhostCosmeticsSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private SpriteSystem _sprite = default!;

    private enum CosmeticLayers : byte
    {
        Hat,
        Mask,
    }

    public override void Initialize()
    {
        SubscribeLocalEvent<GhostCosmeticsComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<GhostCosmeticsComponent, AfterAutoHandleStateEvent>(OnHandleState);
        SubscribeLocalEvent<GhostCosmeticsComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnStartup(Entity<GhostCosmeticsComponent> ent, ref ComponentStartup args)
    {
        UpdateVisuals(ent);
    }

    private void OnHandleState(Entity<GhostCosmeticsComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        UpdateVisuals(ent);
    }

    private void OnShutdown(Entity<GhostCosmeticsComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        RemComp<GhostTrailComponent>(ent);

        if (!TryComp(ent, out SpriteComponent? sprite))
            return;

        HideLayer((ent, sprite), CosmeticLayers.Hat);
        HideLayer((ent, sprite), CosmeticLayers.Mask);
    }

    private void UpdateVisuals(Entity<GhostCosmeticsComponent> ent)
    {
        if (TryComp(ent, out SpriteComponent? sprite))
        {
            UpdateLayer((ent, sprite), CosmeticLayers.Hat, ent.Comp.Hat);
            UpdateLayer((ent, sprite), CosmeticLayers.Mask, ent.Comp.Mask);
        }

        UpdateTrail(ent);
    }

    private void UpdateTrail(Entity<GhostCosmeticsComponent> ent)
    {
        if (ent.Comp.Particles is not { } id ||
            !_prototypes.TryIndex(id, out var proto) ||
            proto.Trail is not { } settings)
        {
            RemComp<GhostTrailComponent>(ent);
            return;
        }

        var trail = EnsureComp<GhostTrailComponent>(ent);
        trail.TrailColor = settings.Color;
        trail.MaxPoints = settings.MaxPoints;
        trail.LineWidth = settings.LineWidth;
        trail.MinDistance = settings.MinDistance;
        trail.DecayDelay = settings.DecayDelay;
        trail.DecayInterval = settings.DecayInterval;
        trail.Shader = settings.Shader is { } shader ? new ProtoId<ShaderPrototype>(shader) : (ProtoId<ShaderPrototype>?) null;
    }

    private void UpdateLayer(Entity<SpriteComponent> sprite, CosmeticLayers key, ProtoId<GhostCosmeticPrototype>? cosmetic)
    {
        if (cosmetic is not { } id ||
            !_prototypes.TryIndex(id, out var proto) ||
            proto.Sprite is not { } specifier)
        {
            HideLayer(sprite, key);
            return;
        }

        var layer = _sprite.LayerMapReserve(sprite.AsNullable(), key);
        _sprite.LayerSetSprite(sprite.AsNullable(), layer, specifier);
        sprite.Comp.LayerSetShader(layer, "unshaded");
        _sprite.LayerSetVisible(sprite.AsNullable(), layer, true);
    }

    private void HideLayer(Entity<SpriteComponent> sprite, CosmeticLayers key)
    {
        if (_sprite.LayerMapTryGet(sprite.AsNullable(), key, out var layer, false))
            _sprite.LayerSetVisible(sprite.AsNullable(), layer, false);
    }
}
