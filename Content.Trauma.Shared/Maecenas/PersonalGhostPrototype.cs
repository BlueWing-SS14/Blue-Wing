// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Roles;
using Content.Trauma.Common.Patrons;

namespace Content.Trauma.Shared.Maecenas;

/// <summary>
/// A ghost sprite players can pick in the maecenas menu.
/// It's available to its <see cref="Ckey"/>s, to players with one of its <see cref="Tiers"/>,
/// or to everyone if it has neither. <see cref="Requirements"/> must always be met.
/// </summary>
[Prototype]
public sealed partial class PersonalGhostPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// Ckeys this ghost is personal to. A personal ghost is applied by default until they pick another one.
    /// </summary>
    [DataField]
    public List<string> Ckey = new();

    /// <summary>
    /// Patron tiers that unlock this ghost. Never applied by default, the player has to pick it.
    /// </summary>
    [DataField]
    public List<ProtoId<PatronTierPrototype>> Tiers = new();

    /// <summary>
    /// Playtime requirements to use this ghost.
    /// </summary>
    [DataField]
    public HashSet<JobRequirement>? Requirements;

    [DataField(required: true)]
    public SpriteSpecifier.Rsi Sprite = default!;

    /// <summary>
    /// Color of the ghost's base layer, null to keep the original one.
    /// </summary>
    [DataField]
    public Color? Color;

    /// <summary>
    /// Scale of the ghost's base layer, for sprites bigger than the standard ghost.
    /// </summary>
    [DataField]
    public Vector2 Scale = Vector2.One;

    /// <summary>
    /// Whether anyone can unlock this ghost without being its owner or a patron.
    /// </summary>
    public bool IsPublic => Ckey.Count == 0 && Tiers.Count == 0;
}
