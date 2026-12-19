// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Shared.Maecenas;

namespace Content.Trauma.Client.Maecenas;

/// <summary>
/// Swaps a ghost's base layer for its personal ghost sprite, and back when the component goes away.
/// </summary>
public sealed partial class PersonalGhostSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private SpriteSystem _sprite = default!;

    private const int BaseLayer = 0;

    public override void Initialize()
    {
        SubscribeLocalEvent<PersonalGhostComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<PersonalGhostComponent, AfterAutoHandleStateEvent>(OnHandleState);
        SubscribeLocalEvent<PersonalGhostComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnStartup(Entity<PersonalGhostComponent> ent, ref ComponentStartup args)
    {
        UpdateSprite(ent);
    }

    private void OnHandleState(Entity<PersonalGhostComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        UpdateSprite(ent);
    }

    private void OnShutdown(Entity<PersonalGhostComponent> ent, ref ComponentShutdown args)
    {
        if (ent.Comp.OriginalSprite is not { } original ||
            TerminatingOrDeleted(ent) ||
            !TryComp(ent, out SpriteComponent? sprite) ||
            !_sprite.TryGetLayer((ent, sprite), BaseLayer, out _, false))
        {
            return;
        }

        _sprite.LayerSetSprite((ent, sprite), BaseLayer, original);
        _sprite.LayerSetScale((ent, sprite), BaseLayer, ent.Comp.OriginalScale);
        _sprite.LayerSetColor((ent, sprite), BaseLayer, ent.Comp.OriginalColor);
    }

    private void UpdateSprite(Entity<PersonalGhostComponent> ent)
    {
        if (!_prototypes.TryIndex(ent.Comp.Ghost, out var ghost) ||
            !TryComp(ent, out SpriteComponent? sprite) ||
            !_sprite.TryGetLayer((ent, sprite), BaseLayer, out var layer, false))
        {
            return;
        }

        if (ent.Comp.OriginalSprite == null && layer.ActualRsi is { } rsi && layer.State.Name is { } state)
        {
            ent.Comp.OriginalSprite = new SpriteSpecifier.Rsi(rsi.Path, state);
            ent.Comp.OriginalScale = layer.Scale;
            ent.Comp.OriginalColor = layer.Color;
        }

        _sprite.LayerSetSprite((ent, sprite), BaseLayer, ghost.Sprite);
        _sprite.LayerSetScale((ent, sprite), BaseLayer, ghost.Scale);
        _sprite.LayerSetColor((ent, sprite), BaseLayer, ghost.Color ?? ent.Comp.OriginalColor);
    }
}
