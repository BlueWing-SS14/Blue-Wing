using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Server._BW.Gulag.Components;
using Content.Server.Administration.Managers;
using Content.Server.Chat.Managers;
using Content.Server.Database;
using Content.Server.GameTicking;
using Content.Server.KillTracking;
using Content.Server.Materials;
using Content.Server.Mind;
using Content.Server.Parallax;
using Content.Server.Popups;
using Content.Server.Preferences.Managers;
using Content.Shared.CCVar;
using Content.Shared.Follower;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Events;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Inventory;
using Content.Shared.Materials;
using Content.Shared.Parallax.Biomes;
using Content.Shared.Popups;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.Station.Systems;
using Content.Shared.Throwing;
using Content.Trauma.Common.Materials;
using Robust.Server.GameObjects;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._BW.Gulag;

/// <summary>
/// Allows players with temporary server bans to serve their sentence by mining ore on a separate map.
/// </summary>
public sealed partial class GulagSystem : EntitySystem
{
    public static readonly TimeSpan DefaultKillSentenceExtension = TimeSpan.FromDays(1);

    private static readonly ResPath GulagMapPath = new("/Maps/_BW/Gulag/gulag.yml");
    private static readonly ProtoId<BiomeTemplatePrototype> GulagBiome = "GulagBiome";
    private static readonly ProtoId<StartingGearPrototype> GulagRegulatingCollarGear = "GulagRegulatingCollarGear";
    private static readonly ProtoId<StartingGearPrototype> GulagGoodBoyCollarGear = "GulagGoodBoyCollarGear";
    private static readonly ProtoId<StartingGearPrototype> GulagPrisonerGear = "GulagPrisonerGear";
    private static readonly ProtoId<StartingGearPrototype> GulagPlasmamanPrisonerGear = "GulagPlasmamanPrisonerGear";
    private static readonly ProtoId<SpeciesPrototype> PlasmamanSpecies = "Plasmaman";
    private static readonly TimeSpan MaxSentenceAdjustment = TimeSpan.FromDays(3650);
    private const int MaxDbEditRetries = 3;

    [Dependency] private IAdminManager _adminManager = default!;
    [Dependency] private BiomeSystem _biome = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IServerDbManager _db = default!;
    [Dependency] private ServerGameTicker _gameTicker = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private MapLoaderSystem _mapLoader = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private MaterialStorageSystem _materialStorage = default!;
    [Dependency] private MetaDataSystem _metaData = default!;
    [Dependency] private MindSystem _mind = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private IPlayerManager _playerManager = default!;
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private IServerPreferencesManager _preferences = default!;
    [Dependency] private IPrototypeManager _prototype = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private GulagRegulatingCollarSystem _regulatingCollar = default!;
    [Dependency] private StationSpawningSystem _spawning = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private UserDbDataManager _userDb = default!;

    private readonly Dictionary<ICommonSession, List<BanDef>> _cachedTemporaryBans = [];
    private readonly Dictionary<ICommonSession, CancellationTokenSource> _sessionLoadCts = [];
    private readonly Dictionary<int, HashSet<ICommonSession>> _cachedBanSessions = [];
    private readonly Dictionary<int, PendingSentenceReduction> _pendingSentenceReductions = [];
    private readonly Dictionary<int, SemaphoreSlim> _banDbLocks = [];
    private readonly HashSet<int> _scheduledReductionFlushes = [];
    private readonly List<EntityCoordinates> _spawnCoordinates = [];

    private readonly TimeSpan _safeguardUpdateRate = TimeSpan.FromSeconds(10);

    private double _pointsToTimeRatio;
    private MapId? _activeMap;
    private EntityUid? _mapEntity;
    private TimeSpan _nextSafeguardUpdate;
    private Task _pendingFlushTask = Task.CompletedTask;

    public bool IsGulagMapActive => _activeMap is not null && _mapEntity is not null;

    public override void Initialize()
    {
        base.Initialize();

        Subs.CVar(_cfg, BWCVars.GulagPointsToTimeRatio, value => _pointsToTimeRatio = value, true);

        _userDb.AddOnLoadPlayer(CachePlayerData);
        _userDb.AddOnFinishLoad(OnPlayerDataLoaded);
        _userDb.AddOnPlayerDisconnect(ClearPlayerData);

        SubscribeLocalEvent<RoundStartingEvent>(OnRoundStarting);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
        SubscribeLocalEvent<PlayerBeforeSpawnEvent>(OnPlayerBeforeSpawn);
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<KillReportedEvent>(OnKillReported);

        SubscribeLocalEvent<GulagOreProcessorComponent, MaterialStorageInsertAttemptEvent>(OnOreInsertAttempt);
        SubscribeLocalEvent<GulagOreProcessorComponent, MaterialEntityInsertedEvent>(OnOreInserted);

        SubscribeLocalEvent<ActorComponent, AttemptFollowEvent>(OnAttemptFollow);
        SubscribeLocalEvent<ActorComponent, GulagChatMessageAttemptEvent>(OnChatMessageAttempt);
    }

    public override void Shutdown()
    {
        base.Shutdown();

        foreach (var cts in _sessionLoadCts.Values)
        {
            cts.Cancel();
            cts.Dispose();
        }

        _sessionLoadCts.Clear();
        _pendingFlushTask = FlushAllPendingSentenceReductionsAsync();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.CurTime >= _nextSafeguardUpdate)
        {
            Safeguard();
            _nextSafeguardUpdate = _timing.CurTime + _safeguardUpdateRate;
        }
    }

    /// <summary>
    /// Refreshes a player's temporary bans and sends them to the gulag if one is active.
    /// Returns true if the player is actively bound to the gulag after handling.
    /// </summary>
    public async Task<bool> HandleTemporaryBanAsync(ICommonSession player)
    {
        var previousExpiration = GetCachedPrimaryExpiration(player);
        await CachePlayerData(player, CancellationToken.None);

        if (!IsSessionConnected(player))
            return false;

        if (!IsSessionGulagged(player, out var bans))
        {
            ReleaseSessionFromGulag(player);
            return false;
        }

        if (IsBoundOnActiveMap(player.AttachedEntity))
        {
            var updatedExpiration = GetPrimaryBan(bans).ExpirationTime;
            if (previousExpiration != updatedExpiration && updatedExpiration is { } expiration)
                NotifySentenceUpdated(player, expiration);
            return true;
        }

        return TrySendToGulag(player);
    }

    /// <summary>
    /// Refreshes sessions that have a cached ban with the specified ID.
    /// </summary>
    public async Task RefreshTemporaryBanAsync(int banId)
    {
        if (!_cachedBanSessions.TryGetValue(banId, out var cachedSessions))
            return;

        foreach (var session in cachedSessions.ToArray())
        {
            var previousExpiration = GetCachedPrimaryExpiration(session);
            await CachePlayerData(session, CancellationToken.None);

            if (!IsSessionConnected(session))
                continue;

            if (!IsSessionGulagged(session, out var bans))
            {
                ReleaseSessionFromGulag(session);
                continue;
            }

            if (IsBoundOnActiveMap(session.AttachedEntity))
            {
                var updatedExpiration = GetPrimaryBan(bans).ExpirationTime;
                if (previousExpiration != updatedExpiration && updatedExpiration is { } expiration)
                    NotifySentenceUpdated(session, expiration);
            }
        }
    }

    /// <summary>
    /// Returns whether a connected user currently has an active temporary server ban.
    /// </summary>
    public bool IsUserGulagged(NetUserId userId)
    {
        return IsUserGulagged(userId, out _);
    }

    /// <summary>
    /// Returns whether a connected user currently has an active temporary server ban.
    /// </summary>
    public bool IsUserGulagged(NetUserId userId, out IReadOnlyList<BanDef> bans)
    {
        if (!_playerManager.TryGetSessionById(userId, out var session))
        {
            bans = Array.Empty<BanDef>();
            return false;
        }

        return IsSessionGulagged(session, out bans);
    }

    /// <summary>
    /// Sends a temporarily banned player to the gulag.
    /// </summary>
    public bool TrySendToGulag(ICommonSession session, HumanoidCharacterProfile? profile = null)
    {
        if (!IsSessionConnected(session) || !IsSessionGulagged(session, out var bans))
            return false;

        if (_mapEntity is null || _activeMap is null)
        {
            Log.Error($"Unable to send {session.Name} ({session.UserId}) to the gulag: gulag map is not loaded.");
            return false;
        }

        if (IsBoundOnActiveMap(session.AttachedEntity))
            return true;

        var primaryBan = GetPrimaryBan(bans);
        var prisonerName = GetPrisonerName(primaryBan);

        if (session.AttachedEntity is { } playerEntity &&
            HasComp<HumanoidProfileComponent>(playerEntity))
        {
            SendEntityToGulag(playerEntity, prisonerName);
        }
        else
        {
            profile ??= _preferences.GetPreferences(session.UserId).SelectedCharacter as HumanoidCharacterProfile;
            if (profile is null)
            {
                Log.Error($"Unable to send {session.Name} ({session.UserId}) to the gulag: selected profile is not humanoid.");
                return false;
            }

            SpawnPlayer(session, profile, prisonerName);
        }

        var expiration = primaryBan.ExpirationTime!.Value;
        var remainingHours = GetRemainingHours(expiration);
        _chat.DispatchServerMessage(session,
            Loc.GetString("gulag-greetings-message", ("hours", remainingHours)));

        return true;
    }

    private async Task CachePlayerData(ICommonSession player, CancellationToken cancel)
    {
        if (!IsSessionConnected(player))
            return;

        var sessionToken = GetOrCreateSessionLoadToken(player);

        var channel = player.Channel;
        ImmutableArray<byte>? hwId = channel.UserData.HWId;
        if (hwId.Value.Length == 0 || !_cfg.GetCVar(CCVars.BanHardwareIds))
            hwId = null;

        var bans = await _db.GetBansAsync(
            channel.RemoteEndPoint.Address,
            player.UserId,
            hwId,
            channel.UserData.ModernHWIds,
            includeUnbanned: false);

        var temporaryBans = bans
            .Where(IsActiveTemporaryBan)
            .ToList();

        if (!IsSessionConnected(player) || sessionToken.IsCancellationRequested)
            return;

        cancel.ThrowIfCancellationRequested();
        ReplaceCachedTemporaryBans(player, temporaryBans);
    }

    private void OnPlayerDataLoaded(ICommonSession player)
    {
        if (!IsSessionConnected(player) || !IsSessionGulagged(player, out _))
            return;

        _chat.DispatchServerMessage(player, Loc.GetString("gulag-chat-join-message"));

        if (_activeMap is not null && player.AttachedEntity is not null)
            TrySendToGulag(player);
    }

    private void ClearPlayerData(ICommonSession player)
    {
        if (_sessionLoadCts.Remove(player, out var cts))
        {
            cts.Cancel();
            cts.Dispose();
        }

        RemoveSessionFromBanIndex(player);
        _cachedTemporaryBans.Remove(player);
    }

    private void OnPlayerBeforeSpawn(PlayerBeforeSpawnEvent ev)
    {
        if (!IsUserGulagged(ev.Player.UserId))
            return;

        if (TrySendToGulag(ev.Player, ev.Profile))
            ev.Handled = true;
    }

    private void OnPlayerAttached(PlayerAttachedEvent ev)
    {
        if (!IsUserGulagged(ev.Player.UserId) ||
            Transform(ev.Entity).MapID == _activeMap)
        {
            return;
        }

        TrySendToGulag(ev.Player);
    }

    private void OnKillReported(ref KillReportedEvent ev)
    {
        if (!HasComp<GulagBoundComponent>(ev.Entity) ||
            ev.Primary is not KillPlayerSource source)
        {
            return;
        }

        if (ev.Suicide ||
            (_playerManager.TryGetSessionByEntity(ev.Entity, out var victimSession) &&
             victimSession.UserId == source.PlayerId))
        {
            return;
        }

        if (_playerManager.TryGetSessionById(source.PlayerId, out var session) &&
            session.AttachedEntity is { } entity &&
            _regulatingCollar.HasTriggeredPenaltyLiquidation(entity))
        {
            return;
        }

        TryExtendSentence(source.PlayerId, DefaultKillSentenceExtension);
    }

    public bool TryExtendSentence(EntityUid playerEntity, TimeSpan sentenceExtension)
    {
        if (!_playerManager.TryGetSessionByEntity(playerEntity, out var session))
            return false;

        return TryExtendSentence(session.UserId, sentenceExtension);
    }

    public bool TryExtendSentence(NetUserId playerId, TimeSpan sentenceExtension)
    {
        if (sentenceExtension <= TimeSpan.Zero ||
            !IsUserGulagged(playerId))
        {
            return false;
        }

        _ = ExtendSentenceAsync(playerId, RoundToMicroseconds(sentenceExtension));
        return true;
    }

    private async Task ExtendSentenceAsync(NetUserId playerId, TimeSpan sentenceExtension)
    {
        if (!IsUserGulagged(playerId, out var bans) ||
            GetPrimaryBan(bans).Id is not { } banId)
        {
            return;
        }

        var dbLock = GetBanLock(banId);
        await dbLock.WaitAsync();
        try
        {
            for (var attempt = 0; attempt < MaxDbEditRetries; attempt++)
            {
                var ban = await _db.GetBanAsync(banId);
                if (ban is null ||
                    !IsActiveTemporaryBan(ban) ||
                    ban.ExpirationTime is not { } expiration)
                {
                    await RefreshTemporaryBanAsync(banId);
                    return;
                }

                var newExpiration = expiration + sentenceExtension;
                if (await _db.TryEditServerBanExpiration(
                        banId,
                        expiration,
                        newExpiration,
                        editedBy: null,
                        DateTimeOffset.UtcNow))
                {
                    UpdateCachedTemporaryBan(WithExpiration(ban, newExpiration));
                    return;
                }
            }

            await RefreshTemporaryBanAsync(banId);
        }
        catch (Exception e)
        {
            Log.Error($"Failed to extend gulag sentence for {playerId} (ban {banId}) by {sentenceExtension}: {e}");
        }
        finally
        {
            dbLock.Release();
        }
    }

    private void OnOreInsertAttempt(Entity<GulagOreProcessorComponent> ent, ref MaterialStorageInsertAttemptEvent args)
    {
        if (_pointsToTimeRatio <= 0 ||
            !_playerManager.TryGetSessionByEntity(args.User, out var session) ||
            !IsSessionGulagged(session, out var bans) ||
            GetPrimaryBan(bans).Id is null)
        {
            args.Handled = true;
            args.Cancelled = true;
        }
    }

    private void OnOreInserted(Entity<GulagOreProcessorComponent> ent, ref MaterialEntityInsertedEvent args)
    {
        if (_pointsToTimeRatio <= 0 ||
            args.User is not { } user ||
            !_playerManager.TryGetSessionByEntity(user, out var session) ||
            !IsSessionGulagged(session, out var bans) ||
            GetPrimaryBan(bans).Id is not { } banId ||
            !TryComp(args.Inserted, out PhysicalCompositionComponent? composition) ||
            !TryComp(ent, out MaterialStorageComponent? storage))
        {
            return;
        }

        var points = 0d;
        foreach (var (materialId, volumePerItem) in composition.MaterialComposition)
        {
            var volume = volumePerItem * args.Count;
            if (volume <= 0)
                continue;

            var material = _prototype.Index<MaterialPrototype>(materialId);
            points += material.Price * volume;
            _materialStorage.TrySetMaterialAmount(ent.Owner, materialId, 0, storage);
        }

        if (points <= 0)
            return;

        if (_pendingSentenceReductions.TryGetValue(banId, out var pending))
            _pendingSentenceReductions[banId] = pending with { Points = pending.Points + points };
        else
            _pendingSentenceReductions[banId] = new PendingSentenceReduction(points);

        ScheduleSentenceReductionFlush(banId);

        var reduction = ConvertPointsToTime(points);
        var reductionSeconds = (int) Math.Round(reduction.TotalSeconds);
        if (reduction > TimeSpan.Zero)
            reductionSeconds = Math.Max(1, reductionSeconds);

        var reductionMinutes = reductionSeconds / 60;
        var remainingSeconds = reductionSeconds % 60;
        _popup.PopupEntity(
            Loc.GetString(
                "gulag-ban-time-changed",
                ("minutes", reductionMinutes),
                ("seconds", remainingSeconds)),
            ent.Owner,
            user,
            PopupType.Medium);
    }

    private void OnRoundStarting(RoundStartingEvent ev)
    {
        var mapEntity = _map.CreateMap(out var mapId, runMapInit: false);
        _metaData.SetEntityName(mapEntity, Loc.GetString("gulag-map-name"));

        if (!_mapLoader.TryLoadGrid(mapId, GulagMapPath, out var grid))
        {
            _map.DeleteMap(mapId);
            Log.Error($"Unable to load gulag map from {GulagMapPath}.");
            return;
        }

        _metaData.SetEntityName(grid.Value, Loc.GetString("gulag-grid-name"));
        _biome.EnsurePlanet(mapEntity, _prototype.Index(GulagBiome));
        _map.InitializeMap(mapId);

        _activeMap = mapId;
        _mapEntity = mapEntity;
        _spawnCoordinates.Clear();

        var query = EntityQueryEnumerator<GulagSpawnPointComponent, TransformComponent>();
        while (query.MoveNext(out _, out _, out var transform))
        {
            if (transform.MapID == mapId)
                _spawnCoordinates.Add(transform.Coordinates);
        }

        if (_spawnCoordinates.Count == 0)
            Log.Error($"No {nameof(GulagSpawnPointComponent)} found on gulag map {GulagMapPath}.");
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        _pendingFlushTask = FlushAllPendingSentenceReductionsAsync();

        _activeMap = null;
        _mapEntity = null;
        _spawnCoordinates.Clear();
        _nextSafeguardUpdate = TimeSpan.Zero;
    }

    private void ScheduleSentenceReductionFlush(int banId)
    {
        if (!_scheduledReductionFlushes.Add(banId))
            return;

        _pendingFlushTask = FlushPendingReductionsForBanAsync(banId);
    }

    private async Task FlushAllPendingSentenceReductionsAsync()
    {
        var banIds = _pendingSentenceReductions.Keys.ToArray();
        if (banIds.Length == 0)
            return;

        var tasks = new List<Task>(banIds.Length);
        foreach (var banId in banIds)
        {
            if (_scheduledReductionFlushes.Add(banId))
                tasks.Add(FlushPendingReductionsForBanAsync(banId));
        }

        if (tasks.Count > 0)
            await Task.WhenAll(tasks);
    }

    private async Task FlushPendingReductionsForBanAsync(int banId)
    {
        var dbLock = GetBanLock(banId);
        var allowImmediateRetry = true;
        try
        {
            while (true)
            {
                await dbLock.WaitAsync();
                try
                {
                    if (!_pendingSentenceReductions.Remove(banId, out var pending) || pending.Points <= 0)
                        return;

                    var reduction = ConvertPointsToTime(pending.Points);
                    if (reduction <= TimeSpan.Zero)
                        return;

                    var applied = false;
                    var banInactive = false;
                    try
                    {
                        for (var attempt = 0; attempt < MaxDbEditRetries; attempt++)
                        {
                            var ban = await _db.GetBanAsync(banId);
                            if (ban is null ||
                                !IsActiveTemporaryBan(ban) ||
                                ban.ExpirationTime is not { } expiration)
                            {
                                banInactive = true;
                                await RefreshTemporaryBanAsync(banId);
                                break;
                            }

                            var newExpiration = expiration - reduction;
                            if (await _db.TryEditServerBanExpiration(
                                    banId,
                                    expiration,
                                    newExpiration,
                                    editedBy: null,
                                    DateTimeOffset.UtcNow))
                            {
                                applied = true;
                                UpdateCachedTemporaryBan(WithExpiration(ban, newExpiration));
                                break;
                            }
                        }

                        if (!applied && !banInactive)
                        {
                            allowImmediateRetry = false;
                            RequeuePendingReduction(banId, pending.Points);
                            await RefreshTemporaryBanAsync(banId);
                            return;
                        }
                    }
                    catch (Exception e)
                    {
                        allowImmediateRetry = false;
                        RequeuePendingReduction(banId, pending.Points);
                        Log.Error($"Failed to reduce gulag sentence for ban {banId}: {e}");
                        return;
                    }
                }
                finally
                {
                    dbLock.Release();
                }

                if (!_pendingSentenceReductions.ContainsKey(banId))
                    return;
            }
        }
        finally
        {
            _scheduledReductionFlushes.Remove(banId);

            if (allowImmediateRetry &&
                _pendingSentenceReductions.ContainsKey(banId) &&
                _scheduledReductionFlushes.Add(banId))
            {
                _pendingFlushTask = FlushPendingReductionsForBanAsync(banId);
            }
        }
    }

    private void RequeuePendingReduction(int banId, double points)
    {
        if (points <= 0)
            return;

        if (_pendingSentenceReductions.TryGetValue(banId, out var existing))
            _pendingSentenceReductions[banId] = existing with { Points = existing.Points + points };
        else
            _pendingSentenceReductions[banId] = new PendingSentenceReduction(points);
    }

    private void Safeguard()
    {
        if (_activeMap is null)
            return;

        var boundSessions = new List<(ICommonSession Session, MapId MapId)>();
        var query = EntityQueryEnumerator<GulagBoundComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var transform))
        {
            if (_playerManager.TryGetSessionByEntity(uid, out var session))
                boundSessions.Add((session, transform.MapID));
        }

        foreach (var (session, mapId) in boundSessions)
        {
            if (!IsSessionGulagged(session, out _))
            {
                ReleaseSessionFromGulag(session);
                continue;
            }

            if (mapId != _activeMap)
                TrySendToGulag(session);
        }
    }

    private void ReleaseSessionFromGulag(ICommonSession session)
    {
        var entity = session.AttachedEntity;
        var wasBound = false;
        var onGulagMap = false;

        if (entity is { } attached && Exists(attached) && !TerminatingOrDeleted(attached))
        {
            wasBound = HasComp<GulagBoundComponent>(attached);
            onGulagMap = _activeMap is not null && Transform(attached).MapID == _activeMap;

            if (wasBound)
                RemComp<GulagBoundComponent>(attached);

            if (wasBound || onGulagMap)
                _regulatingCollar.RemoveWornCollar(attached);
        }

        if (!wasBound && !onGulagMap)
            return;

        if (!IsSessionConnected(session))
            return;

        _chat.DispatchServerMessage(session, Loc.GetString("gulag-released-message"));

        if (!_gameTicker.DummyTicker && _gameTicker.RunLevel == GameRunLevel.InRound)
        {
            _gameTicker.Respawn(session);

            if (wasBound && entity is { } oldEntity && Exists(oldEntity))
                QueueDel(oldEntity);
        }
    }

    private bool IsSessionGulagged(ICommonSession session, out IReadOnlyList<BanDef> bans)
    {
        if (!_cachedTemporaryBans.TryGetValue(session, out var cachedBans))
        {
            bans = Array.Empty<BanDef>();
            return false;
        }

        var removedAny = false;
        for (var i = cachedBans.Count - 1; i >= 0; i--)
        {
            var ban = cachedBans[i];
            if (IsActiveTemporaryBan(ban))
                continue;

            cachedBans.RemoveAt(i);
            removedAny = true;
            if (ban.Id is { } banId)
                RemoveSessionFromBanIndex(session, banId);
        }

        bans = cachedBans;
        if (cachedBans.Count > 0)
            return true;

        if (removedAny)
            ReleaseSessionFromGulag(session);

        return false;
    }

    private bool IsSessionConnected(ICommonSession session)
    {
        return session.Status != SessionStatus.Disconnected &&
               _playerManager.TryGetSessionById(session.UserId, out var current) &&
               current == session;
    }

    private CancellationToken GetOrCreateSessionLoadToken(ICommonSession session)
    {
        if (!_sessionLoadCts.TryGetValue(session, out var cts))
        {
            cts = new CancellationTokenSource();
            _sessionLoadCts[session] = cts;
        }

        return cts.Token;
    }

    private SemaphoreSlim GetBanLock(int banId)
    {
        if (!_banDbLocks.TryGetValue(banId, out var dbLock))
        {
            dbLock = new SemaphoreSlim(1, 1);
            _banDbLocks[banId] = dbLock;
        }

        return dbLock;
    }

    private bool IsBoundOnActiveMap(EntityUid? entity)
    {
        return entity is { } uid &&
               _activeMap is not null &&
               Exists(uid) &&
               HasComp<GulagBoundComponent>(uid) &&
               Transform(uid).MapID == _activeMap;
    }

    private DateTimeOffset? GetCachedPrimaryExpiration(ICommonSession session)
    {
        return IsSessionGulagged(session, out var bans)
            ? GetPrimaryBan(bans).ExpirationTime
            : null;
    }

    private void NotifySentenceUpdated(ICommonSession session, DateTimeOffset expiration)
    {
        _chat.DispatchServerMessage(
            session,
            Loc.GetString("gulag-sentence-updated-message", ("hours", GetRemainingHours(expiration))));
    }

    private static double GetRemainingHours(DateTimeOffset expiration)
    {
        return Math.Max(0, Math.Ceiling((expiration - DateTimeOffset.UtcNow).TotalHours));
    }

    private static bool IsActiveTemporaryBan(BanDef ban)
    {
        return ban.Unban is null &&
               ban.ExpirationTime is { } expiration &&
               expiration > DateTimeOffset.UtcNow;
    }

    private static BanDef GetPrimaryBan(IReadOnlyList<BanDef> bans)
    {
        var primary = bans[0];
        for (var i = 1; i < bans.Count; i++)
        {
            var candidate = bans[i];
            var candidateExp = candidate.ExpirationTime ?? DateTimeOffset.MaxValue;
            var primaryExp = primary.ExpirationTime ?? DateTimeOffset.MaxValue;

            if (candidateExp > primaryExp ||
                (candidateExp == primaryExp && candidate.BanTime > primary.BanTime))
            {
                primary = candidate;
            }
        }

        return primary;
    }

    private void UpdateCachedTemporaryBan(BanDef ban)
    {
        if (ban.Id is not { } banId ||
            !_cachedBanSessions.TryGetValue(banId, out var cachedSessions))
        {
            return;
        }

        foreach (var session in cachedSessions.ToArray())
        {
            if (!_cachedTemporaryBans.TryGetValue(session, out var bans))
                continue;

            var index = bans.FindIndex(cached => cached.Id == banId);
            if (index < 0)
                continue;

            if (IsActiveTemporaryBan(ban))
                bans[index] = ban;
            else
                bans.RemoveAt(index);

            if (!IsSessionGulagged(session, out _))
                ReleaseSessionFromGulag(session);
        }

        if (!IsActiveTemporaryBan(ban))
            _cachedBanSessions.Remove(banId);
    }

    private void ReplaceCachedTemporaryBans(ICommonSession session, List<BanDef> bans)
    {
        RemoveSessionFromBanIndex(session);
        _cachedTemporaryBans[session] = bans;

        foreach (var ban in bans)
        {
            if (ban.Id is not { } banId)
                continue;

            if (!_cachedBanSessions.TryGetValue(banId, out var sessions))
            {
                sessions = [];
                _cachedBanSessions.Add(banId, sessions);
            }

            sessions.Add(session);
        }
    }

    private void RemoveSessionFromBanIndex(ICommonSession session)
    {
        if (!_cachedTemporaryBans.TryGetValue(session, out var bans))
            return;

        foreach (var ban in bans)
        {
            if (ban.Id is { } banId)
                RemoveSessionFromBanIndex(session, banId);
        }
    }

    private void RemoveSessionFromBanIndex(ICommonSession session, int banId)
    {
        if (!_cachedBanSessions.TryGetValue(banId, out var sessions))
            return;

        sessions.Remove(session);
        if (sessions.Count == 0)
            _cachedBanSessions.Remove(banId);
    }

    private static BanDef WithExpiration(BanDef ban, DateTimeOffset expiration)
    {
        return new BanDef(
            ban.Id,
            ban.Type,
            ban.UserIds,
            ban.Addresses,
            ban.HWIds,
            ban.BanTime,
            expiration,
            ban.RoundIds,
            ban.PlaytimeAtNote,
            ban.Reason,
            ban.Severity,
            ban.BanningAdmin,
            ban.Unban,
            ban.ExemptFlags,
            ban.Roles)
            .WithWebhookReason(ban.WebhookReason);
    }

    private void SendEntityToGulag(EntityUid playerEntity, string? prisonerName)
    {
        if (_inventory.TryGetContainerSlotEnumerator(playerEntity, out var enumerator))
        {
            while (enumerator.NextItem(out var item, out var slot))
            {
                if (_inventory.TryUnequip(playerEntity, playerEntity, slot.Name, true, true))
                    _physics.ApplyAngularImpulse(item, ThrowingSystem.ThrowAngularImpulse);
            }
        }

        if (TryComp(playerEntity, out HandsComponent? hands))
        {
            foreach (var hand in _hands.EnumerateHands((playerEntity, hands)))
            {
                _hands.TryDrop((playerEntity, hands), hand, checkActionBlocker: false, doDropInteraction: false);
            }
        }

        _transform.SetCoordinates(playerEntity, GetSpawnPosition());
        _transform.AttachToGridOrMap(playerEntity);

        SetupPrisonerEntity(playerEntity, prisonerName);
    }

    private void SpawnPlayer(ICommonSession session, HumanoidCharacterProfile profile, string prisonerName)
    {
        var mind = _mind.CreateMind(session.UserId, prisonerName);
        _mind.SetUserId(mind, session.UserId);

        var mob = _spawning.SpawnPlayerMob(GetSpawnPosition(), null, profile, null);
        _mind.TransferTo(mind, mob);

        SetupPrisonerEntity(mob, prisonerName);
    }

    private void SetupPrisonerEntity(EntityUid entity, string? prisonerName)
    {
        if (prisonerName is not null)
            _metaData.SetEntityName(entity, prisonerName);

        EnsureComp<GulagBoundComponent>(entity);
        EnsureComp<KillTrackerComponent>(entity);

        var gear = GulagPrisonerGear;
        if (TryComp<HumanoidProfileComponent>(entity, out var humanoid) &&
            humanoid.Species == PlasmamanSpecies)
        {
            gear = GulagPlasmamanPrisonerGear;
        }

        _spawning.EquipStartingGear(entity, gear, raiseEvent: false);
        TryEquipRegulatingCollar(entity, replaceExisting: true);
    }

    public bool TryEquipRegulatingCollar(EntityUid playerEntity, bool replaceExisting = false)
    {
        return TryEquipRegulatingCollar(playerEntity, GulagRegulatingCollarGear, replaceExisting);
    }

    public bool TryEquipGoodBoyCollar(EntityUid playerEntity, bool replaceExisting = false)
    {
        return TryEquipRegulatingCollar(playerEntity, GulagGoodBoyCollarGear, replaceExisting);
    }

    private bool TryEquipRegulatingCollar(EntityUid playerEntity, ProtoId<StartingGearPrototype> collarGear, bool replaceExisting)
    {
        var hasTargetProto = _prototype.Index(collarGear).Equipment.TryGetValue(GulagRegulatingCollarSystem.NeckSlot, out var targetProtoId);

        if (_regulatingCollar.TryGetWornCollar(playerEntity, out var currentCollar))
        {
            if (!replaceExisting)
                return true;

            if (hasTargetProto &&
                MetaData(currentCollar.Owner).EntityPrototype?.ID == targetProtoId.Id)
            {
                return true;
            }

            _inventory.TryUnequip(playerEntity, playerEntity, GulagRegulatingCollarSystem.NeckSlot, silent: true, force: true);
            QueueDel(currentCollar.Owner);
        }
        else if (replaceExisting && _inventory.TryGetSlotEntity(playerEntity, GulagRegulatingCollarSystem.NeckSlot, out _))
        {
            _inventory.TryUnequip(playerEntity, playerEntity, GulagRegulatingCollarSystem.NeckSlot, silent: true, force: true);
        }

        _spawning.EquipStartingGear(playerEntity, collarGear, raiseEvent: false);
        return _regulatingCollar.IsWearingRegulatingCollar(playerEntity);
    }

    private EntityCoordinates GetSpawnPosition()
    {
        if (_spawnCoordinates.Count > 0)
            return _random.Pick(_spawnCoordinates);

        Log.Error($"No {nameof(GulagSpawnPointComponent)} found on the active gulag map; falling back to map origin.");
        return Transform(_mapEntity!.Value).Coordinates;
    }

    private TimeSpan ConvertPointsToTime(double points)
    {
        if (_pointsToTimeRatio <= 0 || points <= 0)
            return TimeSpan.Zero;

        return RoundToMicroseconds(TimeSpan.FromSeconds(Math.Min(points / _pointsToTimeRatio, MaxSentenceAdjustment.TotalSeconds)));
    }

    private static TimeSpan RoundToMicroseconds(TimeSpan value)
    {
        var clamped = value > MaxSentenceAdjustment ? MaxSentenceAdjustment : value;
        var microseconds = Math.Round(clamped.Ticks / 10d);
        return TimeSpan.FromTicks((long) microseconds * 10L);
    }

    private string GetPrisonerName(BanDef ban)
    {
        return Loc.GetString("gulag-prisoner-name", ("banId", ban.Id ?? 0));
    }

    private void OnAttemptFollow(EntityUid uid, ActorComponent component, AttemptFollowEvent args)
    {
        var session = component.PlayerSession;
        if (_adminManager.IsAdmin(session))
            return;

        if (IsUserGulagged(session.UserId))
            args.Cancel();
    }

    private void OnChatMessageAttempt(EntityUid uid, ActorComponent component, GulagChatMessageAttemptEvent args)
    {
        if (IsUserGulagged(component.PlayerSession.UserId))
            args.Cancel();
    }

    private sealed record PendingSentenceReduction(double Points);
}
