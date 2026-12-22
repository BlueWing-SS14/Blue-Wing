// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Common.LinkAccount;

[Serializable, NetSerializable]
public sealed record SharedRMCPatronFull(
    SharedRMCPatronTier? Tier,
    bool Linked,
    Color? GhostColor,
    SharedRMCGhostCosmetics? GhostCosmetics,
    string? OocIcon,
    SharedRMCLobbyMessage? LobbyMessage,
    SharedRMCRoundEndShoutouts? RoundEndShoutout,
    List<SharedRMCPatronTier> Tiers,
    string? PersonalGhost = null
);
