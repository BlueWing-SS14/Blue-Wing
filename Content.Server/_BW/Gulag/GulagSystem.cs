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
using Content.Shared.Ghost.Components;
using Content.Shared.Ghost.Systems;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Inventory;
using Content.Shared.Materials;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Parallax.Biomes;
using Content.Shared.Popups;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.Stacks;
using Content.Shared.Station.Systems;
using Content.Shared.Throwing;
using Content.Shared.Whitelist;
using Content.Trauma.Common.Materials;
using Robust.Server.GameObjects;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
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
    private static readonly TimeSpan SafeguardUpdateRate = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan DeadRespawnDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan BaseRetryBackoff = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MaxRetryBackoff = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan ShutdownDrainTimeout = TimeSpan.FromSeconds(5);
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
    [Dependency] private MobStateSystem _mobState = default!;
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
    [Dependency] private EntityWhitelistSystem _whitelist = default!;

    private readonly Dictionary<ICommonSession, List<BanDef>> _cachedTemporaryBans = [];
    private readonly Dictionary<ICommonSession, ulong> _sessionCacheVersions = [];
    private readonly Dictionary<ICommonSession, CancellationTokenSource> _sessionLoadCts = [];
    private readonly Dictionary<int, HashSet<ICommonSession>> _cachedBanSessions = [];
    private readonly Dictionary<int, double> _pendingSentenceReductions = [];
    private readonly Dictionary<int, Task> _activeReductionFlushes = [];
    private readonly HashSet<Task> _activeReductionDbTasks = [];
    private readonly Dictionary<int, RetryState> _reductionRetryState = [];
    private readonly Dictionary<int, BanLockEntry> _banDbLocks = [];
    private readonly Dictionary<NetUserId, TimeSpan> _pendingDeadRespawns = [];
    private readonly Dictionary<EntityUid, HashSet<NetUserId>> _killPenaltyApplied = [];
    private readonly List<EntityCoordinates> _spawnCoordinates = [];

    private MapId? _activeMap;
    private EntityUid? _mapEntity;
    private EntityUid? _gridEntity;
    private TimeSpan _nextSafeguardUpdate;
    private bool _shuttingDown;

    private bool IsMapLoaded =>
        _activeMap is not null &&
        _mapEntity is not null &&
        Exists(_mapEntity.Value);

    public bool IsGulagMapActive =>
        IsMapLoaded &&
        _gameTicker.RunLevel == GameRunLevel.InRound;

    public override void Initialize()
    {
        base.Initialize();

        _userDb.AddOnLoadPlayer(CachePlayerData);
        _userDb.AddOnFinishLoad(OnPlayerDataLoaded);
        _userDb.AddOnPlayerDisconnect(ClearPlayerData);

        SubscribeLocalEvent<RoundStartingEvent>(OnRoundStarting);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
        SubscribeLocalEvent<PlayerBeforeSpawnEvent>(OnPlayerBeforeSpawn);
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<KillReportedEvent>(OnKillReported);

        SubscribeLocalEvent<GulagBoundComponent, MobStateChangedEvent>(OnBoundMobStateChanged, before: [typeof(GulagRegulatingCollarSystem)]);
        SubscribeLocalEvent<GulagBoundComponent, EntityTerminatingEvent>(OnBoundTerminating);
        SubscribeLocalEvent<GulagBoundComponent, GhostAttemptEvent>(OnBoundGhostAttempt);

        SubscribeLocalEvent<GulagOreProcessorComponent, MaterialStorageInsertAttemptEvent>(OnOreInsertAttempt);
        SubscribeLocalEvent<GulagOreProcessorComponent, MaterialEntityInsertedEvent>(OnOreInserted);

        SubscribeLocalEvent<ActorComponent, AttemptFollowEvent>(OnAttemptFollow);
        SubscribeLocalEvent<ActorComponent, GulagChatMessageAttemptEvent>(OnChatMessageAttempt);
        SubscribeLocalEvent<ActorComponent, GhostAttemptEvent>(OnActorGhostAttempt);
    }

    public override void Shutdown()
    {
        _shuttingDown = true;

        foreach (var cts in _sessionLoadCts.Values)
        {
            cts.Cancel();
            cts.Dispose();
        }

        _sessionLoadCts.Clear();

        DrainPendingReductionsOnShutdown();

        _cachedTemporaryBans.Clear();
        _sessionCacheVersions.Clear();
        _cachedBanSessions.Clear();
        _reductionRetryState.Clear();
        _activeReductionDbTasks.Clear();
        _pendingDeadRespawns.Clear();
        _killPenaltyApplied.Clear();
        _spawnCoordinates.Clear();
        _activeMap = null;
        _mapEntity = null;
        _gridEntity = null;

        foreach (var banId in _banDbLocks.Keys.ToArray())
        {
            var entry = _banDbLocks[banId];
            if (entry.RefCount != 0)
                continue;

            _banDbLocks.Remove(banId);
            entry.Lock.Dispose();
        }

        base.Shutdown();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;

        if (_reductionRetryState.Count > 0)
            ProcessPendingReductionRetries(curTime);

        if (_pendingDeadRespawns.Count > 0)
            ProcessPendingDeadRespawns(curTime);

        if (curTime >= _nextSafeguardUpdate)
        {
            Safeguard();
            _nextSafeguardUpdate = curTime + SafeguardUpdateRate;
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
            ClearCachedTemporaryBans(player);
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
                ClearCachedTemporaryBans(session);
                ReleaseSessionFromGulag(session);
                continue;
            }

            if (IsBoundOnActiveMap(session.AttachedEntity))
            {
                var updatedExpiration = GetPrimaryBan(bans).ExpirationTime;
                if (previousExpiration != updatedExpiration && updatedExpiration is { } expiration)
                    NotifySentenceUpdated(session, expiration);
            }
            else if (IsGulagMapActive)
            {
                TrySendToGulag(session);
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

        if (!IsMapLoaded)
        {
            Log.Error($"Unable to send {session.Name} ({session.UserId}) to the gulag: gulag map is not loaded.");
            return false;
        }

        if (IsBoundOnActiveMap(session.AttachedEntity))
        {
            if (session.AttachedEntity is { } bound && _mobState.IsDead(bound))
                ScheduleDeadRespawn(session.UserId);
            return true;
        }

        var primaryBan = GetPrimaryBan(bans);
        var prisonerName = GetPrisonerName(primaryBan);

        profile ??= _preferences.GetPreferences(session.UserId).SelectedCharacter as HumanoidCharacterProfile;
        if (profile is not null)
        {
            CleanupReplacedEntityAndMind(session, session.AttachedEntity);
            SpawnPlayer(session, profile, prisonerName);
        }
        else if (session.AttachedEntity is { } playerEntity &&
                 HasComp<HumanoidProfileComponent>(playerEntity))
        {
            SendEntityToGulag(playerEntity, prisonerName);
        }
        else
        {
            Log.Error($"Unable to send {session.Name} ({session.UserId}) to the gulag: selected profile is not humanoid.");
            return false;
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
        var version = NextSessionCacheVersion(player);

        var channel = player.Channel;
        ImmutableArray<byte>? hwId = channel.UserData.HWId;
        if (hwId is not { IsDefaultOrEmpty: false } || !_cfg.GetCVar(CCVars.BanHardwareIds))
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

        if (_shuttingDown || !IsSessionConnected(player) || sessionToken.IsCancellationRequested)
            return;

        cancel.ThrowIfCancellationRequested();

        if (_sessionCacheVersions.GetValueOrDefault(player) != version)
            return;

        ReplaceCachedTemporaryBans(player, temporaryBans);
    }

    private void OnPlayerDataLoaded(ICommonSession player)
    {
        if (!IsSessionConnected(player))
            return;

        if (!IsSessionGulagged(player, out _))
        {
            ClearCachedTemporaryBans(player);
            if (IsBoundEntity(player.AttachedEntity))
                ReleaseSessionFromGulag(player);
            return;
        }

        _chat.DispatchServerMessage(player, Loc.GetString("gulag-chat-join-message"));

        if (IsGulagMapActive && player.AttachedEntity is not null)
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
        _sessionCacheVersions.Remove(player);
        _pendingDeadRespawns.Remove(player.UserId);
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
        if (!IsSessionGulagged(ev.Player, out _))
        {
            if (IsBoundEntity(ev.Entity))
                ReleaseSessionFromGulag(ev.Player);
            return;
        }

        if (!IsGulagMapActive)
            return;

        if (IsBoundOnActiveMap(ev.Entity))
        {
            if (_mobState.IsDead(ev.Entity))
                ScheduleDeadRespawn(ev.Player.UserId);
            return;
        }

        TrySendToGulag(ev.Player);
    }

    private void OnBoundMobStateChanged(Entity<GulagBoundComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Alive)
        {
            _killPenaltyApplied.Remove(ent.Owner);
        }
        else if (args.NewMobState >= MobState.SoftCrit &&
                 args.OldMobState < args.NewMobState &&
                 args.Origin is { } origin &&
                 origin != ent.Owner &&
                 HasComp<HumanoidProfileComponent>(ent.Owner) &&
                 !_mobState.IsDead(origin) &&
                 _playerManager.TryGetSessionByEntity(origin, out var attackerSession) &&
                 IsSessionGulagged(attackerSession, out _) &&
                 _regulatingCollar.TryGetWornCollar(origin, out var collar) &&
                 !collar.Comp.LiquidationTriggered &&
                 !collar.Comp.LiquidationSentenceApplied &&
                 collar.Comp.LiquidationSentenceExtension > TimeSpan.Zero)
        {
            MarkKillPenaltyApplied(ent.Owner, attackerSession.UserId);
        }

        if (!_playerManager.TryGetSessionByEntity(ent.Owner, out var session))
            return;

        if (args.NewMobState == MobState.Dead)
        {
            if (IsSessionGulagged(session, out _))
                ScheduleDeadRespawn(session.UserId);
        }
        else
        {
            _pendingDeadRespawns.Remove(session.UserId);
        }
    }

    private void OnBoundTerminating(Entity<GulagBoundComponent> ent, ref EntityTerminatingEvent args)
    {
        _killPenaltyApplied.Remove(ent.Owner);
    }

    private void OnBoundGhostAttempt(Entity<GulagBoundComponent> ent, ref GhostAttemptEvent args)
    {
        if (!_playerManager.TryGetSessionByEntity(ent.Owner, out var session) ||
            IsSessionGulagged(session, out _))
        {
            args.Cancelled = true;
        }
    }

    private void OnActorGhostAttempt(Entity<ActorComponent> ent, ref GhostAttemptEvent args)
    {
        if (IsSessionGulagged(ent.Comp.PlayerSession, out _))
            args.Cancelled = true;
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

        if (!MarkKillPenaltyApplied(ev.Entity, source.PlayerId))
            return;

        TryExtendSentence(source.PlayerId, DefaultKillSentenceExtension);
    }

    private bool MarkKillPenaltyApplied(EntityUid victim, NetUserId attackerId)
    {
        if (!_killPenaltyApplied.TryGetValue(victim, out var penalized))
        {
            penalized = [];
            _killPenaltyApplied[victim] = penalized;
        }

        return penalized.Add(attackerId);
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

        var lockEntry = AcquireBanLock(banId);
        var entered = false;
        try
        {
            await lockEntry.Lock.WaitAsync();
            entered = true;

            var maxExpiration = RoundToMicrosecondsDown(DateTimeOffset.MaxValue);

            for (var attempt = 0; attempt < MaxDbEditRetries; attempt++)
            {
                var ban = await _db.GetBanAsync(banId);
                if (ban is null ||
                    !IsActiveTemporaryBan(ban) ||
                    ban.ExpirationTime is not { } expiration)
                {
                    if (!_shuttingDown)
                        await RefreshTemporaryBanAsync(banId);
                    return;
                }

                if (expiration >= maxExpiration)
                    return;

                var newExpiration = maxExpiration - expiration < sentenceExtension
                    ? maxExpiration
                    : expiration + sentenceExtension;

                if (await _db.TryEditServerBanExpiration(
                        banId,
                        expiration,
                        newExpiration,
                        editedBy: null,
                        DateTimeOffset.UtcNow))
                {
                    if (!_shuttingDown)
                    {
                        UpdateCachedTemporaryBan(WithExpiration(ban, newExpiration));
                        if (_playerManager.TryGetSessionById(playerId, out var session) &&
                            IsSessionConnected(session))
                        {
                            NotifySentenceUpdated(session, newExpiration);
                        }
                    }

                    return;
                }
            }

            if (!_shuttingDown)
                await RefreshTemporaryBanAsync(banId);
        }
        catch (Exception e)
        {
            Log.Error($"Failed to extend gulag sentence for {playerId} (ban {banId}) by {sentenceExtension}: {e}");
        }
        finally
        {
            ReleaseBanLock(banId, lockEntry, entered);
        }
    }

    private void OnOreInsertAttempt(Entity<GulagOreProcessorComponent> ent, ref MaterialStorageInsertAttemptEvent args)
    {
        if (!_playerManager.TryGetSessionByEntity(args.User, out var session) ||
            !IsSessionGulagged(session, out var bans) ||
            GetPrimaryBan(bans).Id is null ||
            !TryComp(args.Item, out PhysicalCompositionComponent? composition))
        {
            args.Handled = true;
            args.Cancelled = true;
            return;
        }

        var count = TryComp<StackComponent>(args.Item, out var stack) ? stack.Count : 1;
        if (!TryCalculateTimeReduction(ent, count, composition, out _, out _, out _))
        {
            args.Handled = true;
            args.Cancelled = true;
        }
    }

    private void OnOreInserted(Entity<GulagOreProcessorComponent> ent, ref MaterialEntityInsertedEvent args)
    {
        if (args.User is not { } user ||
            !_playerManager.TryGetSessionByEntity(user, out var session) ||
            !IsSessionGulagged(session, out var bans) ||
            GetPrimaryBan(bans).Id is not { } banId ||
            !TryComp(args.Inserted, out PhysicalCompositionComponent? composition) ||
            !TryComp(ent, out MaterialStorageComponent? storage))
        {
            return;
        }

        if (!TryCalculateTimeReduction(ent, args.Count, composition, out var reductionSecondsTotal, out var materialsToClear, out var errorMessage))
        {
            if (errorMessage is not null)
                Log.Warning($"{errorMessage} (inserted {ToPrettyString(args.Inserted)}).");

            foreach (var (materialId, volumePerItem) in composition.MaterialComposition)
            {
                if ((long) volumePerItem * args.Count > 0)
                    _materialStorage.TrySetMaterialAmount(ent.Owner, materialId, 0, storage);
            }

            return;
        }

        foreach (var materialId in materialsToClear)
        {
            _materialStorage.TrySetMaterialAmount(ent.Owner, materialId, 0, storage);
        }

        RequeuePendingReduction(banId, reductionSecondsTotal);
        ScheduleSentenceReductionFlush(banId);

        var reduction = ConvertSecondsToTime(reductionSecondsTotal);
        var reductionSeconds = (int) Math.Round(reduction.TotalSeconds);
        if (reductionSeconds <= 0)
            return;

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

    private static bool TryCalculateTimeReduction(
        Entity<GulagOreProcessorComponent> ent,
        int count,
        PhysicalCompositionComponent composition,
        out double totalSeconds,
        out List<string> materialsToClear,
        out string? errorMessage)
    {
        totalSeconds = 0d;
        materialsToClear = new List<string>(composition.MaterialComposition.Count);
        errorMessage = null;

        if (count <= 0)
        {
            errorMessage = $"Invalid gulag ore stack count '{count}'";
            return false;
        }

        foreach (var (materialId, volumePerItem) in composition.MaterialComposition)
        {
            var volume = (long) volumePerItem * count;
            if (volume <= 0)
                continue;

            if (!ent.Comp.MaterialTimeReductions.TryGetValue(materialId, out var secondsPerUnit))
            {
                errorMessage = $"No fixed gulag sentence reduction configured for material '{materialId}'";
                return false;
            }

            if (!double.IsFinite(secondsPerUnit) || secondsPerUnit <= 0)
            {
                errorMessage = $"Invalid gulag ore time reduction '{secondsPerUnit}' for material '{materialId}'";
                return false;
            }

            var contribution = secondsPerUnit * count;
            if (!double.IsFinite(contribution) || contribution <= 0)
            {
                errorMessage = $"Invalid gulag ore time reduction for material '{materialId}'";
                return false;
            }

            totalSeconds += contribution;
            materialsToClear.Add(materialId);
        }

        if (!double.IsFinite(totalSeconds) || totalSeconds <= 0)
        {
            errorMessage = "Inserted gulag ore produced no valid sentence reduction";
            return false;
        }

        return true;
    }

    private void OnRoundStarting(RoundStartingEvent ev)
    {
        if (_activeMap is { } existingMap && _mapEntity is { } existingMapEntity && Exists(existingMapEntity))
            _map.DeleteMap(existingMap);

        _activeMap = null;
        _mapEntity = null;
        _gridEntity = null;
        _spawnCoordinates.Clear();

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
        _gridEntity = grid.Value;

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
        _ = FlushAllPendingSentenceReductionsAsync(force: true);

        _activeMap = null;
        _mapEntity = null;
        _gridEntity = null;
        _spawnCoordinates.Clear();
        _pendingDeadRespawns.Clear();
        _killPenaltyApplied.Clear();
        _nextSafeguardUpdate = TimeSpan.Zero;
    }

    private Task ScheduleSentenceReductionFlush(int banId, bool force = false)
    {
        if (_shuttingDown)
            return Task.CompletedTask;

        if (_activeReductionFlushes.TryGetValue(banId, out var existing))
            return existing;

        if (!force &&
            _reductionRetryState.TryGetValue(banId, out var retry) &&
            _timing.CurTime < retry.NextRetryAt)
        {
            return Task.CompletedTask;
        }

        var task = RunReductionFlushAsync(banId);
        if (!task.IsCompleted)
            _activeReductionFlushes[banId] = task;

        return task;
    }

    private async Task RunReductionFlushAsync(int banId)
    {
        try
        {
            await FlushPendingReductionsForBanAsync(banId);
        }
        finally
        {
            _activeReductionFlushes.Remove(banId);
        }
    }

    private async Task FlushAllPendingSentenceReductionsAsync(bool force = true)
    {
        var seenTasks = new HashSet<Task>();
        var attemptedBanIds = new HashSet<int>();
        while (true)
        {
            var batch = new List<Task>();

            foreach (var (banId, activeTask) in _activeReductionFlushes)
            {
                if (seenTasks.Add(activeTask))
                {
                    attemptedBanIds.Add(banId);
                    batch.Add(activeTask);
                }
            }

            foreach (var banId in _pendingSentenceReductions.Keys.ToArray())
            {
                if (attemptedBanIds.Contains(banId) && _reductionRetryState.ContainsKey(banId))
                    continue;

                var task = ScheduleSentenceReductionFlush(banId, force);
                attemptedBanIds.Add(banId);
                if (!task.IsCompleted && seenTasks.Add(task))
                    batch.Add(task);
            }

            if (batch.Count == 0)
                return;

            await Task.WhenAll(batch);
        }
    }

    private async Task FlushPendingReductionsForBanAsync(int banId)
    {
        var lockEntry = AcquireBanLock(banId);
        var entered = false;
        try
        {
            while (!_shuttingDown)
            {
                await lockEntry.Lock.WaitAsync();
                entered = true;
                try
                {
                    if (!_pendingSentenceReductions.TryGetValue(banId, out var pendingPoints) ||
                        !double.IsFinite(pendingPoints) ||
                        pendingPoints <= 0)
                    {
                        _pendingSentenceReductions.Remove(banId);
                        _reductionRetryState.Remove(banId);
                        return;
                    }

                    var reduction = ConvertSecondsToTime(pendingPoints);
                    if (reduction <= TimeSpan.Zero)
                        return;

                    _pendingSentenceReductions.Remove(banId);

                    try
                    {
                        var dbTask = ApplySentenceReductionDbAsync(_db, banId, reduction);
                        if (!dbTask.IsCompleted)
                            _activeReductionDbTasks.Add(dbTask);

                        ReductionDbResult result;
                        try
                        {
                            result = await dbTask;
                        }
                        finally
                        {
                            _activeReductionDbTasks.Remove(dbTask);
                        }

                        if (result.BanInactive)
                        {
                            _reductionRetryState.Remove(banId);
                            if (!_shuttingDown)
                                await RefreshTemporaryBanAsync(banId);
                        }
                        else if (result.Applied)
                        {
                            _reductionRetryState.Remove(banId);
                            if (!_shuttingDown && result.UpdatedBan is { } updatedBan)
                                UpdateCachedTemporaryBan(updatedBan);
                        }
                        else
                        {
                            if (!_shuttingDown)
                            {
                                RequeuePendingReduction(banId, pendingPoints);
                                ScheduleReductionRetryBackoff(banId);
                                await RefreshTemporaryBanAsync(banId);
                            }
                            return;
                        }
                    }
                    catch (Exception e)
                    {
                        if (!_shuttingDown)
                        {
                            RequeuePendingReduction(banId, pendingPoints);
                            ScheduleReductionRetryBackoff(banId);
                        }
                        Log.Error($"Failed to reduce gulag sentence for ban {banId}: {e}");
                        return;
                    }
                }
                finally
                {
                    lockEntry.Lock.Release();
                    entered = false;
                }

                if (!_pendingSentenceReductions.TryGetValue(banId, out var remaining) ||
                    ConvertSecondsToTime(remaining) <= TimeSpan.Zero)
                {
                    return;
                }
            }
        }
        finally
        {
            ReleaseBanLock(banId, lockEntry, entered);
        }
    }

    private static async Task<ReductionDbResult> ApplySentenceReductionDbAsync(
        IServerDbManager db,
        int banId,
        TimeSpan reduction)
    {
        for (var attempt = 0; attempt < MaxDbEditRetries; attempt++)
        {
            var ban = await db.GetBanAsync(banId).ConfigureAwait(false);
            if (ban is null ||
                !IsActiveTemporaryBan(ban) ||
                ban.ExpirationTime is not { } expiration)
            {
                return new ReductionDbResult(Applied: false, BanInactive: true, UpdatedBan: null);
            }

            var now = DateTimeOffset.UtcNow;
            var newExpiration = expiration - reduction;
            if (newExpiration < now)
                newExpiration = now;

            if (await db.TryEditServerBanExpiration(
                    banId,
                    expiration,
                    newExpiration,
                    editedBy: null,
                    now).ConfigureAwait(false))
            {
                return new ReductionDbResult(Applied: true, BanInactive: false, UpdatedBan: WithExpiration(ban, newExpiration));
            }
        }

        return new ReductionDbResult(Applied: false, BanInactive: false, UpdatedBan: null);
    }

    private void DrainPendingReductionsOnShutdown()
    {
        var activeDbTasks = _activeReductionDbTasks.ToArray();
        var pendingSnapshot = _pendingSentenceReductions.ToArray();
        _pendingSentenceReductions.Clear();

        if (activeDbTasks.Length == 0 && pendingSnapshot.Length == 0)
            return;

        var db = _db;
        var log = Log;
        var deadline = DateTime.UtcNow + ShutdownDrainTimeout;

        if (pendingSnapshot.Length > 0)
        {
            var drainTask = Task.Run(async () =>
            {
                foreach (var (banId, seconds) in pendingSnapshot)
                {
                    var reduction = ConvertSecondsToTime(seconds);
                    if (reduction <= TimeSpan.Zero)
                        continue;

                    try
                    {
                        await ApplySentenceReductionDbAsync(db, banId, reduction).ConfigureAwait(false);
                    }
                    catch (Exception e)
                    {
                        log.Error($"Failed to flush gulag sentence reduction for ban {banId} during shutdown: {e}");
                    }
                }
            });

            try
            {
                var remaining = deadline - DateTime.UtcNow;
                if (remaining <= TimeSpan.Zero || !drainTask.Wait(remaining))
                    log.Warning("Timed out waiting for pending gulag sentence reductions to flush during shutdown.");
            }
            catch (Exception e)
            {
                log.Error($"Error while draining pending gulag sentence reductions during shutdown: {e}");
            }
        }

        if (activeDbTasks.Length > 0)
        {
            try
            {
                var remaining = deadline - DateTime.UtcNow;
                if (remaining <= TimeSpan.Zero || !Task.WhenAll(activeDbTasks).Wait(remaining))
                    log.Warning($"Timed out waiting for {activeDbTasks.Length} in-flight gulag sentence reduction DB operation(s) during shutdown.");
            }
            catch (Exception e)
            {
                log.Error($"Error while waiting for in-flight gulag sentence reduction DB operations during shutdown: {e}");
            }
        }
    }

    private void ProcessPendingReductionRetries(TimeSpan curTime)
    {
        foreach (var (banId, retry) in _reductionRetryState.ToArray())
        {
            if (!_pendingSentenceReductions.TryGetValue(banId, out var points) ||
                !double.IsFinite(points) ||
                points <= 0)
            {
                _pendingSentenceReductions.Remove(banId);
                _reductionRetryState.Remove(banId);
                continue;
            }

            if (curTime < retry.NextRetryAt || _activeReductionFlushes.ContainsKey(banId))
                continue;

            ScheduleSentenceReductionFlush(banId, force: true);
        }
    }

    private void ScheduleReductionRetryBackoff(int banId)
    {
        if (_shuttingDown)
            return;

        var retryCount = _reductionRetryState.TryGetValue(banId, out var existing)
            ? existing.RetryCount + 1
            : 1;

        var multiplier = 1 << Math.Min(retryCount - 1, 5);
        var delay = TimeSpan.FromTicks(Math.Min(BaseRetryBackoff.Ticks * multiplier, MaxRetryBackoff.Ticks));
        _reductionRetryState[banId] = new RetryState(_timing.CurTime + delay, retryCount);
    }

    private void RequeuePendingReduction(int banId, double points)
    {
        if (!double.IsFinite(points) || points <= 0)
            return;

        _pendingSentenceReductions[banId] = _pendingSentenceReductions.GetValueOrDefault(banId) + points;
    }

    private void ProcessPendingDeadRespawns(TimeSpan curTime)
    {
        foreach (var (userId, respawnAt) in _pendingDeadRespawns.ToArray())
        {
            if (curTime < respawnAt)
                continue;

            _pendingDeadRespawns.Remove(userId);

            if (!IsGulagMapActive ||
                !_playerManager.TryGetSessionById(userId, out var session) ||
                !IsSessionConnected(session))
            {
                continue;
            }

            if (!IsSessionGulagged(session, out var bans))
            {
                ClearCachedTemporaryBans(session);
                ReleaseSessionFromGulag(session);
                continue;
            }

            if (session.AttachedEntity is { } attached &&
                Exists(attached) &&
                !TerminatingOrDeleted(attached) &&
                !_mobState.IsDead(attached))
            {
                continue;
            }

            var profile = _preferences.GetPreferences(session.UserId).SelectedCharacter as HumanoidCharacterProfile;
            if (profile is null)
            {
                Log.Error($"Unable to respawn dead gulag prisoner {session.Name} ({session.UserId}): selected profile is not humanoid.");
                continue;
            }

            var prisonerName = GetPrisonerName(GetPrimaryBan(bans));
            CleanupReplacedEntityAndMind(session, session.AttachedEntity);
            SpawnPlayer(session, profile, prisonerName);
        }
    }

    private void ScheduleDeadRespawn(NetUserId userId)
    {
        if (!_pendingDeadRespawns.ContainsKey(userId))
            _pendingDeadRespawns[userId] = _timing.CurTime + DeadRespawnDelay;
    }

    private void Safeguard()
    {
        if (!IsGulagMapActive)
            return;

        var checkedSessions = new HashSet<ICommonSession>();
        var boundEntries = new List<(ICommonSession Session, EntityUid Entity, MapId MapId)>();
        var query = EntityQueryEnumerator<GulagBoundComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var transform))
        {
            if (_playerManager.TryGetSessionByEntity(uid, out var session))
                boundEntries.Add((session, uid, transform.MapID));
        }

        foreach (var (session, entity, mapId) in boundEntries)
        {
            checkedSessions.Add(session);

            if (!IsSessionGulagged(session, out _))
            {
                ClearCachedTemporaryBans(session);
                ReleaseSessionFromGulag(session);
                continue;
            }

            if (mapId != _activeMap)
            {
                ReturnBoundEntityToGulag(entity);
            }
            else if (_mobState.IsDead(entity))
            {
                ScheduleDeadRespawn(session.UserId);
            }
        }

        foreach (var session in _cachedTemporaryBans.Keys.ToArray())
        {
            if (checkedSessions.Contains(session) || !IsSessionConnected(session))
                continue;

            if (!IsSessionGulagged(session, out _))
            {
                ClearCachedTemporaryBans(session);
                ReleaseSessionFromGulag(session);
                continue;
            }

            if (!IsBoundOnActiveMap(session.AttachedEntity))
                TrySendToGulag(session);
            else if (session.AttachedEntity is { } attached && _mobState.IsDead(attached))
                ScheduleDeadRespawn(session.UserId);
        }
    }

    private void ReleaseSessionFromGulag(ICommonSession session)
    {
        _pendingDeadRespawns.Remove(session.UserId);

        var entity = session.AttachedEntity;
        var wasBound = false;
        var onGulagMap = false;

        if (entity is { } attached && Exists(attached) && !TerminatingOrDeleted(attached))
        {
            wasBound = HasComp<GulagBoundComponent>(attached);
            onGulagMap = IsMapLoaded && Transform(attached).MapID == _activeMap;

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
        if (!_cachedTemporaryBans.TryGetValue(session, out var cachedBans) || cachedBans.Count == 0)
        {
            bans = Array.Empty<BanDef>();
            return false;
        }

        var allActive = true;
        foreach (var ban in cachedBans)
        {
            if (!IsActiveTemporaryBan(ban))
            {
                allActive = false;
                break;
            }
        }

        if (allActive)
        {
            bans = cachedBans;
            return true;
        }

        var activeBans = new List<BanDef>(cachedBans.Count);
        foreach (var ban in cachedBans)
        {
            if (IsActiveTemporaryBan(ban))
                activeBans.Add(ban);
        }

        bans = activeBans;
        return activeBans.Count > 0;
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

    private ulong NextSessionCacheVersion(ICommonSession session)
    {
        var version = _sessionCacheVersions.GetValueOrDefault(session) + 1;
        _sessionCacheVersions[session] = version;
        return version;
    }

    private BanLockEntry AcquireBanLock(int banId)
    {
        if (!_banDbLocks.TryGetValue(banId, out var entry))
        {
            entry = new BanLockEntry();
            _banDbLocks[banId] = entry;
        }

        entry.RefCount++;
        return entry;
    }

    private void ReleaseBanLock(int banId, BanLockEntry entry, bool entered)
    {
        if (entered)
            entry.Lock.Release();

        entry.RefCount--;
        if (entry.RefCount == 0 &&
            _banDbLocks.TryGetValue(banId, out var current) &&
            current == entry)
        {
            _banDbLocks.Remove(banId);
            entry.Lock.Dispose();
        }
    }

    private bool IsBoundOnActiveMap(EntityUid? entity)
    {
        return entity is { } uid &&
               IsMapLoaded &&
               Exists(uid) &&
               !TerminatingOrDeleted(uid) &&
               HasComp<GulagBoundComponent>(uid) &&
               Transform(uid).MapID == _activeMap;
    }

    private bool IsBoundEntity(EntityUid? entity)
    {
        return entity is { } uid &&
               Exists(uid) &&
               !TerminatingOrDeleted(uid) &&
               HasComp<GulagBoundComponent>(uid);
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
            NextSessionCacheVersion(session);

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
            {
                ClearCachedTemporaryBans(session);
                ReleaseSessionFromGulag(session);
            }
        }

        if (!IsActiveTemporaryBan(ban))
            _cachedBanSessions.Remove(banId);
    }

    private void ClearCachedTemporaryBans(ICommonSession session)
    {
        RemoveSessionFromBanIndex(session);
        _cachedTemporaryBans.Remove(session);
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

    private void ReturnBoundEntityToGulag(EntityUid entity)
    {
        if (!Exists(entity) || TerminatingOrDeleted(entity))
            return;

        _transform.SetCoordinates(entity, GetSpawnPosition());
        _transform.AttachToGridOrMap(entity);
        TryEquipRegulatingCollar(entity, replaceExisting: false);
    }

    private void DropInventoryAndHands(EntityUid entity, bool force)
    {
        if (_inventory.TryGetContainerSlotEnumerator(entity, out var enumerator))
        {
            while (enumerator.NextItem(out var item, out var slot))
            {
                if (_inventory.TryUnequip(entity, entity, slot.Name, silent: true, force: force))
                    _physics.ApplyAngularImpulse(item, ThrowingSystem.ThrowAngularImpulse);
            }
        }

        if (TryComp(entity, out HandsComponent? hands))
        {
            foreach (var hand in _hands.EnumerateHands((entity, hands)))
            {
                _hands.TryDrop((entity, hands), hand, checkActionBlocker: false, doDropInteraction: false);
            }
        }
    }

    private void CleanupReplacedEntityAndMind(ICommonSession session, EntityUid? oldEntity)
    {
        EntityUid? oldMindId = null;
        EntityUid? oldOwnedEntity = null;
        if (_mind.TryGetMind(session, out var mindId, out var mind))
        {
            oldMindId = mindId;
            oldOwnedEntity = mind.OwnedEntity;
        }

        if (oldEntity is { } existing && Exists(existing) && !TerminatingOrDeleted(existing))
        {
            var isGhost = HasComp<GhostComponent>(existing);
            var isHumanoid = HasComp<HumanoidProfileComponent>(existing);
            var wasBound = HasComp<GulagBoundComponent>(existing);

            if (isHumanoid)
            {
                if (_regulatingCollar.TryGetWornCollar(existing, out _))
                    _regulatingCollar.RemoveWornCollar(existing);

                DropInventoryAndHands(existing, force: !wasBound);
            }

            _mind.WipeMind(session);

            if (isGhost || (isHumanoid && (oldOwnedEntity is null || oldOwnedEntity == existing)))
                QueueDel(existing);
        }
        else
        {
            _mind.WipeMind(session);
        }

        if (oldMindId is { } mindToDelete && Exists(mindToDelete) && !TerminatingOrDeleted(mindToDelete))
            QueueDel(mindToDelete);
    }

    private void SendEntityToGulag(EntityUid playerEntity, string? prisonerName)
    {
        DropInventoryAndHands(playerEntity, force: true);

        _transform.SetCoordinates(playerEntity, GetSpawnPosition());
        _transform.AttachToGridOrMap(playerEntity);

        SetupPrisonerEntity(playerEntity, prisonerName);
    }

    private void SpawnPlayer(ICommonSession session, HumanoidCharacterProfile profile, string prisonerName)
    {
        var mind = _mind.CreateMind(session.UserId, prisonerName);
        var mob = _spawning.SpawnPlayerMob(GetSpawnPosition(), null, profile, null);

        SetupPrisonerEntity(mob, prisonerName);

        _pendingDeadRespawns.Remove(session.UserId);

        _mind.TransferTo(mind, mob);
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
        if (!_prototype.Index(collarGear).Equipment.TryGetValue(GulagRegulatingCollarSystem.NeckSlot, out var targetProtoId))
            return false;

        if (!_inventory.TryGetSlotContainer(playerEntity, GulagRegulatingCollarSystem.NeckSlot, out _, out var slotDef))
            return false;

        if (slotDef.Whitelist is { } whitelist && !_whitelist.IsWhitelistPass(whitelist, targetProtoId))
            return false;

        if (slotDef.Blacklist is { } blacklist && _whitelist.IsWhitelistPass(blacklist, targetProtoId))
            return false;

        if (_regulatingCollar.TryGetWornCollar(playerEntity, out var currentCollar))
        {
            if (!replaceExisting)
                return true;

            if (MetaData(currentCollar.Owner).EntityPrototype?.ID == targetProtoId.Id)
                return true;

            if (!_inventory.TryUnequip(playerEntity, playerEntity, GulagRegulatingCollarSystem.NeckSlot, silent: true, force: true))
                return false;

            QueueDel(currentCollar.Owner);
        }
        else if (replaceExisting && _inventory.TryGetSlotEntity(playerEntity, GulagRegulatingCollarSystem.NeckSlot, out _))
        {
            if (!_inventory.TryUnequip(playerEntity, playerEntity, GulagRegulatingCollarSystem.NeckSlot, silent: true, force: true))
                return false;
        }

        _spawning.EquipStartingGear(playerEntity, collarGear, raiseEvent: false);
        return _regulatingCollar.IsWearingRegulatingCollar(playerEntity);
    }

    private EntityCoordinates GetSpawnPosition()
    {
        if (_spawnCoordinates.Count > 0)
            return _random.Pick(_spawnCoordinates);

        if (_gridEntity is { } gridUid &&
            Exists(gridUid) &&
            TryComp<MapGridComponent>(gridUid, out var gridComp))
        {
            Log.Error($"No {nameof(GulagSpawnPointComponent)} found on the active gulag map; falling back to grid center.");
            return new EntityCoordinates(gridUid, gridComp.LocalAABB.Center);
        }

        Log.Error($"No {nameof(GulagSpawnPointComponent)} found on the active gulag map; falling back to map origin.");
        return Transform(_mapEntity!.Value).Coordinates;
    }

    private static TimeSpan ConvertSecondsToTime(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds <= 0)
            return TimeSpan.Zero;

        return RoundToMicroseconds(TimeSpan.FromSeconds(Math.Min(seconds, MaxSentenceAdjustment.TotalSeconds)));
    }

    private static TimeSpan RoundToMicroseconds(TimeSpan value)
    {
        var clamped = value > MaxSentenceAdjustment ? MaxSentenceAdjustment : value;
        var microseconds = Math.Round(clamped.Ticks / 10d);
        return TimeSpan.FromTicks((long) microseconds * 10L);
    }

    private static DateTimeOffset RoundToMicrosecondsDown(DateTimeOffset value)
    {
        var ticks = value.Ticks - (value.Ticks % 10L);
        return new DateTimeOffset(ticks, value.Offset);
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

        if (IsSessionGulagged(session, out _))
            args.Cancel();
    }

    private void OnChatMessageAttempt(EntityUid uid, ActorComponent component, GulagChatMessageAttemptEvent args)
    {
        if (IsSessionGulagged(component.PlayerSession, out _))
            args.Cancel();
    }

    private readonly record struct ReductionDbResult(bool Applied, bool BanInactive, BanDef? UpdatedBan);

    private readonly record struct RetryState(TimeSpan NextRetryAt, int RetryCount);

    private sealed class BanLockEntry
    {
        public readonly SemaphoreSlim Lock = new(1, 1);
        public int RefCount;
    }
}
