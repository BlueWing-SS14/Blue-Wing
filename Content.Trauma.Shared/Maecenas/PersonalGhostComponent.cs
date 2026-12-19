// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared.Maecenas;

/// <summary>
/// Replaces a ghost's sprite with a <see cref="PersonalGhostPrototype"/>.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class PersonalGhostComponent : Component
{
    [DataField, AutoNetworkedField]
    public ProtoId<PersonalGhostPrototype> Ghost;

    // Client-side: the base layer as it was before the personal sprite was applied.
    [ViewVariables]
    public SpriteSpecifier.Rsi? OriginalSprite;

    [ViewVariables]
    public Vector2 OriginalScale = Vector2.One;

    [ViewVariables]
    public Color OriginalColor = Color.White;
}

/// <summary>
/// Sent by the client to pick a personal ghost, or null for the standard ghost.
/// </summary>
[Serializable, NetSerializable]
public sealed class ChangePersonalGhostEvent : EntityEventArgs
{
    public ProtoId<PersonalGhostPrototype>? Ghost;
}
