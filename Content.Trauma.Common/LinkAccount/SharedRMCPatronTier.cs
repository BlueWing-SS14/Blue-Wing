// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Common.Patrons;

namespace Content.Trauma.Common.LinkAccount;

[Serializable, NetSerializable]
public sealed record SharedRMCPatronTier(
    ProtoId<PatronTierPrototype>? Id, // null for database tiers without a prototype
    bool ShowOnCredits,
    bool GhostColor,
    bool GhostCosmetics,
    bool GhostParticles,
    bool LobbyMessage,
    bool RoundEndShoutout,
    bool OocIcons,
    string Tier,
    string? Icon
);
