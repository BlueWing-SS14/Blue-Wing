// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Common.Patrons;

/// <summary>
/// A patron (maecenas) tier and the perks it unlocks.
/// Players are matched to a tier by <see cref="DatabaseId"/>, the id of their row in <c>rmc_patron_tiers</c>.
/// </summary>
[Prototype]
public sealed partial class PatronTierPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Id of the matching <c>rmc_patron_tiers</c> row.
    /// </summary>
    [DataField(required: true)]
    public int DatabaseId;

    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// Discord role of the tier. Informational only, tiers are assigned outside of the game.
    /// </summary>
    [DataField]
    public ulong DiscordRole;

    /// <summary>
    /// Lower priority tiers are listed first and used as the primary tier.
    /// </summary>
    [DataField]
    public int Priority;

    /// <summary>
    /// OOC icon used when the player hasn't picked one.
    /// </summary>
    [DataField]
    public ProtoId<OocIconPrototype>? Icon;

    [DataField]
    public bool ShowOnCredits;

    [DataField]
    public bool GhostColor;

    [DataField]
    public bool GhostCosmetics;

    /// <summary>
    /// Allows picking a ghost effect (trail).
    /// </summary>
    [DataField]
    public bool GhostParticles;

    [DataField]
    public bool LobbyMessage;

    [DataField]
    public bool RoundEndShoutout;

    /// <summary>
    /// Tiers whose OOC icons can be picked by this tier.
    /// </summary>
    [DataField]
    public List<ProtoId<PatronTierPrototype>> OocIconTiers = new();
}
