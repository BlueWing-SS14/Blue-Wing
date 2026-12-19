// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Common.Patrons;

/// <summary>
/// An icon shown before a player's name in OOC chat.
/// </summary>
[Prototype]
public sealed partial class OocIconPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public SpriteSpecifier Icon = default!;

    /// <summary>
    /// Tier this icon belongs to. Optional for personal icons.
    /// </summary>
    [DataField]
    public ProtoId<PatronTierPrototype>? Tier;

    /// <summary>
    /// Ckeys that can use this icon as a personal one, regardless of their tiers.
    /// </summary>
    [DataField]
    public List<string> Ckey = new();
}
