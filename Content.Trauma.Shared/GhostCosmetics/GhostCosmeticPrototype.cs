// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Shared.GhostTrail;

namespace Content.Trauma.Shared.GhostCosmetics;

public enum GhostCosmeticCategory : byte
{
    /// <summary>
    /// Ghost effects, currently trails.
    /// </summary>
    Particles,
    Hat,
    Mask,
}

/// <summary>
/// A cosmetic patrons can put on their ghost.
/// </summary>
[Prototype]
public sealed partial class GhostCosmeticPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name { get; private set; }

    [DataField(required: true)]
    public GhostCosmeticCategory Category { get; private set; }

    /// <summary>
    /// Sprite layer drawn over the ghost, for hats and masks.
    /// </summary>
    [DataField]
    public SpriteSpecifier? Sprite { get; private set; }

    /// <summary>
    /// Trail left behind the ghost, for effects.
    /// </summary>
    [DataField]
    public TrailSettings? Trail { get; private set; }
}
