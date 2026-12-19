// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client.Players.PlayTimeTracking;
using Content.Shared.Roles;
using Content.Trauma.Common.LinkAccount;
using Content.Trauma.Common.Patrons;
using Content.Trauma.Shared.Maecenas;
using Robust.Shared.Player;

namespace Content.Trauma.Client.LinkAccount;

public sealed partial class LinkAccountManager : ILinkAccountManager
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private JobRequirementsManager _jobRequirements = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private ISharedPlayerManager _player = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;

    private readonly List<SharedRMCPatron> _allPatrons = [];

    public SharedRMCPatronTier? Tier { get; set; }
    public List<SharedRMCPatronTier> Tiers { get; private set; } = [];
    public bool Linked { get; private set; }
    public Color? GhostColor { get; set; }
    public SharedRMCGhostCosmetics? GhostCosmetics { get; set; }
    public string? OocIcon { get; set; }
    public SharedRMCLobbyMessage? LobbyMessage { get; set; }
    public SharedRMCRoundEndShoutouts? RoundEndShoutout { get; set; }
    public string? PersonalGhost { get; set; }

    public event Action<Guid>? CodeReceived;

    public event Action? Updated;

    /// <summary>
    /// The local player's ckey, for personal perks.
    /// </summary>
    public string? Ckey => _player.LocalSession?.Name;

    private void OnCode(LinkAccountCodeMsg message)
    {
        CodeReceived?.Invoke(message.Code);
    }

    private void OnStatus(LinkAccountStatusMsg ev)
    {
        Tier = ev.Patron?.Tier;
        Tiers = ev.Patron?.Tiers ?? [];
        Linked = ev.Patron?.Linked ?? false;
        GhostColor = ev.Patron?.GhostColor;
        GhostCosmetics = ev.Patron?.GhostCosmetics;
        OocIcon = ev.Patron?.OocIcon;
        LobbyMessage = ev.Patron?.LobbyMessage;
        RoundEndShoutout = ev.Patron?.RoundEndShoutout;
        PersonalGhost = ev.Patron?.PersonalGhost;
        Updated?.Invoke();
    }

    private void OnPatronList(RMCPatronListMsg ev)
    {
        _allPatrons.Clear();
        _allPatrons.AddRange(ev.Patrons);
    }

    public IReadOnlyList<SharedRMCPatron> GetPatrons()
        => _allPatrons;

    public bool IsPatron(ICommonSession player)
        => player == _player.LocalSession && IsPatron();

    public bool IsPatron()
#if DEBUG
        => true;
#else
        => Tier != null;
#endif

    /// <summary>
    /// Tier prototype ids of the local player.
    /// </summary>
    public List<ProtoId<PatronTierPrototype>> GetTierIds()
    {
        return Tiers
            .Select(tier => tier.Id)
            .OfType<ProtoId<PatronTierPrototype>>()
            .ToList();
    }

    public bool HasPersonalPerks()
    {
        return Ckey is { } ckey && MaecenasPersonal.HasPersonalPerks(_prototypes, ckey);
    }

    /// <summary>
    /// Ghosts the local player can pick in the maecenas menu.
    /// </summary>
    public List<PersonalGhostPrototype> GetAvailableGhosts()
    {
        if (Ckey is not { } ckey)
            return [];

        return MaecenasPersonal.GetAvailableGhosts(_prototypes, ckey, GetTierIds(), RequirementsMet);
    }

    public bool RequirementsMet(PersonalGhostPrototype ghost)
    {
        if (_player.LocalSession is not { } session)
            return false;

        var times = _jobRequirements.GetPlayTimes(session);
        return JobRequirements.TryRequirementsMet(ghost.Requirements, times, out _, _entMan, _prototypes, null);
    }

    public bool CanViewPatronPerks()
    {
        return Tier != null || HasPersonalPerks() || GetAvailableGhosts().Count > 0;
    }

    public string? GetOocIcon(NetUserId user)
        => null;

    void IPostInjectInit.PostInject()
    {
        _net.RegisterNetMessage<LinkAccountCodeMsg>(OnCode);
        _net.RegisterNetMessage<LinkAccountRequestMsg>();
        _net.RegisterNetMessage<LinkAccountStatusMsg>(OnStatus);
        _net.RegisterNetMessage<RMCPatronListMsg>(OnPatronList);
        _net.RegisterNetMessage<RMCClearGhostColorMsg>();
        _net.RegisterNetMessage<RMCChangeGhostColorMsg>();
        _net.RegisterNetMessage<RMCChangeLobbyMessageMsg>();
        _net.RegisterNetMessage<RMCChangeNTShoutoutMsg>();
    }
}
