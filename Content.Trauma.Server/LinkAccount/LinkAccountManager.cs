// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Server.Database;
using Content.Trauma.Common.LinkAccount;
using Content.Trauma.Common.Patrons;
using Content.Trauma.Shared.Maecenas;
using Robust.Server.Player;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Trauma.Server.LinkAccount;

public sealed partial class LinkAccountManager : ILinkAccountManager
{
    [Dependency] private IServerDbManager _db = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private UserDbDataManager _userDb = default!;

    private readonly Dictionary<NetUserId, TimeSpan> _lastRequest = new();
    private readonly TimeSpan _minimumWait = TimeSpan.FromSeconds(0.5);
    private readonly Dictionary<NetUserId, SharedRMCPatronFull> _connected = new();
    private readonly Dictionary<NetUserId, ProtoId<PatronTierPrototype>> _fauxPatronAssignments = new();
    private readonly Dictionary<(NetUserId, PersonalSetting), TimeSpan> _lastPersonalSave = new();
    private readonly TimeSpan _personalSaveWait = TimeSpan.FromSeconds(1);
    private readonly List<SharedRMCPatron> _allPatrons = [];
    private readonly List<(string Message, string User)> _lobbyMessages = [];
    private readonly List<string> _shoutouts = [];

    public event Action? PatronsReloaded;
    public event Action<(NetUserId Id, SharedRMCPatronFull Patron)>? PatronUpdated;

    private async Task LoadData(ICommonSession player, CancellationToken cancel)
    {
        var patron = await _db.GetPatron(player.UserId, cancel);
        var linked = await _db.HasLinkedAccount(player.UserId, cancel);
        var personal = await _db.GetMaecenasPersonal(player.UserId, cancel);
        cancel.ThrowIfCancellationRequested();

        var sharedTier = patron?.Tier is { } tier ? GetSharedTier(tier) : null;
        List<SharedRMCPatronTier> sharedTiers = sharedTier == null ? [] : [sharedTier];

        SharedRMCLobbyMessage? lobbyMessage = null;
        if (patron?.LobbyMessage is { Message.Length: > 0 } patronMsg)
            lobbyMessage = new SharedRMCLobbyMessage(patronMsg.Message);

        SharedRMCRoundEndShoutouts? shoutouts = null;
        if (patron?.RoundEndNTShoutout is { Name.Length: > 0 } ntName)
            shoutouts = new SharedRMCRoundEndShoutouts(ntName.Name);

        Color? ghostColor = null;
        if (patron?.GhostColor is { } patronColor)
        {
            var sysColor = System.Drawing.Color.FromArgb(patronColor);
            ghostColor = new Color(sysColor.R, sysColor.G, sysColor.B, sysColor.A);
        }

        SharedRMCGhostCosmetics? ghostCosmetics = null;
        if (personal is { } p && (p.GhostParticles != null || p.GhostHat != null || p.GhostMask != null))
            ghostCosmetics = new SharedRMCGhostCosmetics(p.GhostParticles, p.GhostHat, p.GhostMask);

        _connected[player.UserId] = new SharedRMCPatronFull(
            sharedTier,
            linked,
            ghostColor,
            ghostCosmetics,
            personal?.OocIcon,
            lobbyMessage,
            shoutouts,
            sharedTiers,
            personal?.Ghost);
    }

    private void FinishLoad(ICommonSession player)
    {
        SendPatronStatus(player);
    }

    private void ClientDisconnected(ICommonSession player)
    {
        _connected.Remove(player.UserId);
        _lastRequest.Remove(player.UserId);
        foreach (var setting in Enum.GetValues<PersonalSetting>())
        {
            _lastPersonalSave.Remove((player.UserId, setting));
        }
    }

    public void SendPatronStatus(ICommonSession player)
    {
        var connected = GetPatron(player.UserId);
        var msg = new LinkAccountStatusMsg { Patron = connected, };
        _net.ServerSendMessage(msg, player.Channel);
        SendPatrons(player);
    }

    private void OnRequest(LinkAccountRequestMsg message)
    {
        var user = message.MsgChannel.UserId;
        var time = _timing.RealTime;
        if (_lastRequest.TryGetValue(user, out var last) &&
            last + _minimumWait > time)
        {
            return;
        }

        _lastRequest[user] = time;

        var code = Guid.NewGuid();
        _db.SetLinkingCode(user, code);

        var response = new LinkAccountCodeMsg { Code = code };
        _net.ServerSendMessage(response, message.MsgChannel);
    }

    private void OnClearGhostColor(RMCClearGhostColorMsg message)
    {
        SetGhostColor(message.MsgChannel.UserId, null);
    }

    private void OnChangeGhostColor(RMCChangeGhostColorMsg message)
    {
        SetGhostColor(message.MsgChannel.UserId, message.Color);
    }

    private void OnChangeLobbyMessage(RMCChangeLobbyMessageMsg message)
    {
        var text = message.Text;
        if (text == null)
            return;

        var user = message.MsgChannel.UserId;
        if (GetPatron(user)?.Tier is not { LobbyMessage: true })
            return;

        if (text.Length > SharedRMCLobbyMessage.CharacterLimit)
            text = text[..SharedRMCLobbyMessage.CharacterLimit];

        _db.SetLobbyMessage(user, text);
    }

    private void OnChangeNTShoutout(RMCChangeNTShoutoutMsg message)
    {
        var name = message.Name;
        if (name == null)
            return;

        var user = message.MsgChannel.UserId;
        if (GetPatron(user)?.Tier is not { RoundEndShoutout: true })
            return;

        if (name.Length > SharedRMCRoundEndShoutouts.CharacterLimit)
            name = name[..SharedRMCRoundEndShoutouts.CharacterLimit];

        _db.SetNTShoutout(user, name);
    }

    private void SetGhostColor(NetUserId user, Color? color)
    {
        if (GetPatron(user)?.Tier is not { GhostColor: true })
            return;

        _db.SetGhostColor(user, color == null
            ? null
            : System.Drawing.Color.FromArgb(color.Value.ToArgb()));

        UpdateConnected(user, connected => connected with { GhostColor = color });
    }

    /// <summary>
    /// Saves validated ghost cosmetic ids, dropping the ones the player's tier doesn't allow.
    /// </summary>
    public void SetGhostCosmetics(NetUserId user, string? particles, string? hat, string? mask)
    {
        if (GetPatron(user)?.Tier is not { } tier ||
            !tier.GhostCosmetics && !tier.GhostParticles)
        {
            return;
        }

        if (!tier.GhostParticles)
            particles = null;

        if (!tier.GhostCosmetics)
        {
            hat = null;
            mask = null;
        }

        var cosmetics = particles == null && hat == null && mask == null
            ? null
            : new SharedRMCGhostCosmetics(particles, hat, mask);

        if (GetPatron(user)?.GhostCosmetics == cosmetics || !TryStartPersonalSave(user, PersonalSetting.GhostCosmetics))
            return;

        _db.SetPersonalGhostCosmetics(user, particles, hat, mask);
        UpdateConnected(user, connected => connected with { GhostCosmetics = cosmetics });
    }

    public void SetOocIcon(NetUserId user, string? icon)
    {
        var tiers = GetPatronTiers(user);
        var personalIcons = GetPersonalOocIcons(user);
        if (tiers.Count == 0 && personalIcons.Count == 0)
            return;

        if (icon != null &&
            (!_prototypes.TryIndex<OocIconPrototype>(icon, out var iconProto) ||
             !CanUseOocIcon(tiers, personalIcons, iconProto)))
        {
            return;
        }

        if (GetPatron(user)?.OocIcon == icon || !TryStartPersonalSave(user, PersonalSetting.OocIcon))
            return;

        _db.SetPersonalOocIcon(user, icon);
        UpdateConnected(user, connected => connected with { OocIcon = icon });
    }

    /// <summary>
    /// The OOC icon to show for a player: their pick if they can still use it, otherwise their default one.
    /// </summary>
    public string? GetOocIcon(NetUserId user)
    {
        var tiers = GetPatronTiers(user);
        var personalIcons = GetPersonalOocIcons(user);
        if (tiers.Count == 0 && personalIcons.Count == 0)
            return null;

        if (GetPatron(user)?.OocIcon is { } selected &&
            _prototypes.TryIndex<OocIconPrototype>(selected, out var icon) &&
            CanUseOocIcon(tiers, personalIcons, icon))
        {
            return icon.ID;
        }

        if (personalIcons.Count > 0)
            return personalIcons[0].ID;

        return tiers.Select(tier => tier.Icon).FirstOrDefault(tierIcon => tierIcon != null)?.Id;
    }

    private List<OocIconPrototype> GetPersonalOocIcons(NetUserId user)
    {
        return _player.TryGetSessionById(user, out var session)
            ? MaecenasPersonal.GetPersonalOocIcons(_prototypes, session.Name)
            : [];
    }

    /// <summary>
    /// Rate limits personal setting writes, so clients can't spam database writes.
    /// </summary>
    private bool TryStartPersonalSave(NetUserId user, PersonalSetting setting)
    {
        var time = _timing.RealTime;
        if (_lastPersonalSave.TryGetValue((user, setting), out var last) && last + _personalSaveWait > time)
            return false;

        _lastPersonalSave[(user, setting)] = time;
        return true;
    }

    private enum PersonalSetting : byte
    {
        Ghost,
        OocIcon,
        GhostCosmetics,
    }

    private static bool CanUseOocIcon(IReadOnlyList<PatronTierPrototype> tiers, List<OocIconPrototype> personalIcons, OocIconPrototype icon)
    {
        return tiers.Any(tier => tier.CanUse(icon)) || personalIcons.Contains(icon);
    }

    /// <summary>
    /// Saves the player's personal ghost choice: a personal ghost id or <see cref="MaecenasPersonal.DefaultGhost"/>.
    /// The caller must check the player can use the ghost.
    /// </summary>
    public void SetPersonalGhost(NetUserId user, string ghost)
    {
        if (GetPatron(user)?.PersonalGhost == ghost || !TryStartPersonalSave(user, PersonalSetting.Ghost))
            return;

        _db.SetPersonalGhost(user, ghost);
        UpdateConnected(user, connected => connected with { PersonalGhost = ghost });
    }

    private void UpdateConnected(NetUserId user, Func<SharedRMCPatronFull, SharedRMCPatronFull> update)
    {
        if (!_connected.TryGetValue(user, out var connected))
            return;

        connected = update(connected);
        _connected[user] = connected;
        PatronUpdated?.Invoke((user, GetPatron(user) ?? connected));
    }

    /// <summary>
    /// Tier prototypes of a player, faux tier included.
    /// </summary>
    public IReadOnlyList<PatronTierPrototype> GetPatronTiers(NetUserId user)
    {
        if (GetPatron(user) is not { } patron)
            return [];

        var tiers = new List<PatronTierPrototype>();
        foreach (var tier in patron.Tiers)
        {
            if (tier.Id is { } id && _prototypes.TryIndex(id, out var proto))
                tiers.Add(proto);
        }

        return tiers;
    }

    /// <summary>
    /// Gets the perks of a database tier from its prototype, or from the row itself if no prototype has its id.
    /// </summary>
    private SharedRMCPatronTier GetSharedTier(RMCPatronTier tier)
    {
        if (_prototypes.GetPatronTierByDatabaseId(tier.Id) is { } proto)
            return GetSharedTier(proto);

        return new SharedRMCPatronTier(
            null,
            tier.ShowOnCredits,
            tier.GhostColor,
            false,
            false,
            tier.LobbyMessage,
            tier.RoundEndShoutout,
            false,
            tier.Name,
            null
        );
    }

    private SharedRMCPatronTier GetSharedTier(PatronTierPrototype proto)
    {
        return new SharedRMCPatronTier(
            proto.ID,
            proto.ShowOnCredits,
            proto.GhostColor,
            proto.GhostCosmetics,
            proto.GhostParticles,
            proto.LobbyMessage,
            proto.RoundEndShoutout,
            _prototypes.GetAvailableOocIcons(proto).Any(),
            Loc.GetString(proto.Name),
            proto.Icon
        );
    }

    /// <summary>
    /// Whether a database tier allows something, checked against its prototype if there is one.
    /// </summary>
    private bool TierAllows(int tierId, bool databaseValue, Func<PatronTierPrototype, bool> perk)
    {
        return _prototypes.GetPatronTierByDatabaseId(tierId) is { } proto
            ? perk(proto)
            : databaseValue;
    }

    public async Task ReloadPatron(ICommonSession player)
    {
        await LoadData(player, CancellationToken.None);
        SendPatronStatus(player);

        if (_connected.TryGetValue(player.UserId, out var connected))
            PatronUpdated?.Invoke((player.UserId, GetPatron(player.UserId) ?? connected));
    }

    public async Task RefreshAllPatrons()
    {
        var patrons = await _db.GetAllPatrons();
        var messages = await _db.GetLobbyMessages();
        var shoutouts = await _db.GetShoutouts();

        _allPatrons.Clear();
        _lobbyMessages.Clear();
        _shoutouts.Clear();

        foreach (var patron in patrons)
        {
            if (_prototypes.GetPatronTierByDatabaseId(patron.TierId) is { } proto)
            {
                if (proto.ShowOnCredits)
                    _allPatrons.Add(new SharedRMCPatron(patron.Player.LastSeenUserName, proto.ID));

                continue;
            }

            _allPatrons.Add(new SharedRMCPatron(patron.Player.LastSeenUserName, patron.Tier.Name));
        }

        foreach (var (message, user, tierId, tierAllows) in messages)
        {
            if (TierAllows(tierId, tierAllows, tier => tier.LobbyMessage))
                _lobbyMessages.Add((message, user));
        }

        foreach (var (name, tierId, tierAllows) in shoutouts)
        {
            if (TierAllows(tierId, tierAllows, tier => tier.RoundEndShoutout))
                _shoutouts.Add(name);
        }

        PatronsReloaded?.Invoke();
    }

    public (string Message, string User)? GetRandomLobbyMessage()
    {
        if (_lobbyMessages.Count == 0)
            return null;

        return _random.Pick(_lobbyMessages);
    }

    public string GetRandomShoutout()
    {
        if (_shoutouts.Count == 0)
            return "John Nanotrasen";

        return _random.Pick(_shoutouts);
    }

    public void SendPatronsToAll()
    {
        var msg = new RMCPatronListMsg { Patrons = _allPatrons };
        _net.ServerSendToAll(msg);
    }

    public void SendPatrons(ICommonSession player)
    {
        var msg = new RMCPatronListMsg { Patrons = _allPatrons };
        _net.ServerSendMessage(msg, player.Channel);
    }

    public IReadOnlyList<SharedRMCPatron> GetPatrons()
        => _allPatrons;

    public bool IsPatron(ICommonSession player)
        => GetPatron(player)?.Tier != null;

    public bool IsPatron()
        => false;

    public bool CanViewPatronPerks()
        => false;

    public SharedRMCPatronFull? GetPatron(ICommonSession player)
        => GetPatron(player.UserId);

    public SharedRMCPatronFull? GetPatron(NetUserId userId)
    {
        var connected = _connected.GetValueOrDefault(userId);
        if (!_fauxPatronAssignments.TryGetValue(userId, out var tierId) ||
            !_prototypes.TryIndex(tierId, out var tier))
        {
            return connected;
        }

        var sharedTier = GetSharedTier(tier);
        return new SharedRMCPatronFull(
            Tier: sharedTier,
            Linked: connected?.Linked ?? false,
            GhostColor: connected?.GhostColor,
            GhostCosmetics: connected?.GhostCosmetics,
            OocIcon: connected?.OocIcon,
            LobbyMessage: connected?.LobbyMessage,
            RoundEndShoutout: connected?.RoundEndShoutout,
            Tiers: [sharedTier],
            PersonalGhost: connected?.PersonalGhost
        );
    }

    /// <summary>
    /// Gives a player a tier until the server restarts, without touching the database. Null removes it.
    /// </summary>
    public void AssignFauxPatron(NetUserId userId, ProtoId<PatronTierPrototype>? tierId)
    {
        if (tierId == null)
            _fauxPatronAssignments.Remove(userId);
        else if (_prototypes.HasIndex(tierId.Value))
            _fauxPatronAssignments[userId] = tierId.Value;
    }

    public IReadOnlyDictionary<NetUserId, ProtoId<PatronTierPrototype>> GetAllFauxPatronAssignments()
        => _fauxPatronAssignments;

    /// <summary>
    /// Sends a player's patron status to them and reapplies their ghost perks.
    /// </summary>
    public void RefreshPatron(ICommonSession player)
    {
        SendPatronStatus(player);
        if (GetPatron(player.UserId) is { } patron)
            PatronUpdated?.Invoke((player.UserId, patron));
    }

    void IPostInjectInit.PostInject()
    {
        _net.RegisterNetMessage<LinkAccountRequestMsg>(OnRequest);
        _net.RegisterNetMessage<LinkAccountCodeMsg>();
        _net.RegisterNetMessage<LinkAccountStatusMsg>();
        _net.RegisterNetMessage<RMCPatronListMsg>();
        _net.RegisterNetMessage<RMCClearGhostColorMsg>(OnClearGhostColor);
        _net.RegisterNetMessage<RMCChangeGhostColorMsg>(OnChangeGhostColor);
        _net.RegisterNetMessage<RMCChangeLobbyMessageMsg>(OnChangeLobbyMessage);
        _net.RegisterNetMessage<RMCChangeNTShoutoutMsg>(OnChangeNTShoutout);
        _userDb.AddOnLoadPlayer(LoadData);
        _userDb.AddOnFinishLoad(FinishLoad);
        _userDb.AddOnPlayerDisconnect(ClientDisconnected);
    }
}
