using System.Linq;
using System.Numerics;
using Content.Server._BW.Gulag;
using Content.Server.Atmos.Components;
using Content.Server.Cloning;
using Content.Server.Ghost;
using Content.Server.Mech.Systems;
using Content.Server.Medical;
using Content.Server.Mind;
using Content.Server.Preferences.Managers;
using Content.Server.Storage.EntitySystems;
using Content.Medical.Common.Body;
using Content.Shared._BW.NanoParty;
using Content.Shared.ActionBlocker;
using Content.Shared.Buckle;
using Content.Shared.Cloning;
using Content.Shared.Damage.Systems;
using Content.Shared.Database;
using Content.Shared.Dataset;
using Content.Shared.GameTicking;
using Content.Shared.Ghost;
using Content.Shared.Ghost.Components;
using Content.Shared.Ghost.Systems;
using Content.Shared.Gibbing;
using Content.Shared.Humanoid;
using Content.Shared.Interaction.Components;
using Content.Shared.Mech.Components;
using Content.Shared.Medical.Cryogenics;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.Station.Systems;
using Content.Shared.Storage.Components;
using Content.Shared.Temperature.Components;
using Robust.Shared.Audio;
using Robust.Shared.Containers;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._BW.NanoParty;

public sealed partial class NanoPartySystem
{
    private const float BodyCameraZoom = 0.6f;

    private static readonly EntProtoId SpectatorId = "BWNanoPartySpectator";
    private static readonly EntProtoId FlashId = "EffectFlashBluespace";
    private static readonly ProtoId<CloningSettingsPrototype> DoubleSettings = "BWNanoPartyDouble";
    private static readonly ProtoId<StartingGearPrototype> Gear = "BWNanoPartyGear";
    private static readonly SoundSpecifier LeaveSound = new SoundPathSpecifier("/Audio/Effects/teleport_departure.ogg");
    private static readonly SoundSpecifier ArriveSound = new SoundPathSpecifier("/Audio/Effects/teleport_arrival.ogg");
    private static readonly SoundSpecifier OutSound = new SoundPathSpecifier("/Audio/Machines/buzz-two.ogg");
    private static readonly SoundSpecifier FinishSound = new SoundPathSpecifier("/Audio/Machines/high_tech_confirm.ogg");
    private static readonly TimeSpan SpectatorDelay = TimeSpan.FromSeconds(2.5);

    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private CloningSystem _cloning = default!;
    [Dependency] private CryoPodSystem _cryoPod = default!;
    [Dependency] private EntityStorageSystem _entityStorage = default!;
    [Dependency] private GhostSystem _ghost = default!;
    [Dependency] private GibbingSystem _gibbing = default!;
    [Dependency] private GulagSystem _gulag = default!;
    [Dependency] private IServerPreferencesManager _preferences = default!;
    [Dependency] private MechSystem _mech = default!;
    [Dependency] private MetaDataSystem _meta = default!;
    [Dependency] private MindSystem _mind = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private PullingSystem _pulling = default!;
    [Dependency] private SharedBuckleSystem _buckle = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private StationSpawningSystem _spawning = default!;

    private EntityUid? _storage;

    private void InitializeContestants()
    {
        SubscribeLocalEvent<NanoPartyContestantComponent, MobStateChangedEvent>(OnMobState);
        SubscribeLocalEvent<NanoPartyContestantComponent, EntityTerminatingEvent>(OnTerminating);
        SubscribeLocalEvent<NanoPartyContestantComponent, GhostAttemptEvent>(OnGhostAttempt);
        SubscribeLocalEvent<NanoPartySpectatorComponent, GhostAttemptEvent>(OnSpectatorGhostAttempt);
    }

    public NanoPartyCandidateStatus GetCandidateStatus(ICommonSession session)
    {
        if (IsOnAir && _contestants.Any(contestant => contestant.User == session.UserId))
            return NanoPartyCandidateStatus.OnAir;

        if (_gulag.IsUserGulagged(session.UserId))
            return NanoPartyCandidateStatus.Gulag;

        if (session.Status != SessionStatus.InGame || session.AttachedEntity is not { } entity)
            return NanoPartyCandidateStatus.Lobby;

        return HasComp<GhostComponent>(entity) ? NanoPartyCandidateStatus.Observer : NanoPartyCandidateStatus.Ready;
    }

    public string GetCharacterName(ICommonSession session)
    {
        return session.AttachedEntity is { } entity ? Name(entity) : session.Name;
    }

    public IEnumerable<EntityUid> GetPlaying()
    {
        foreach (var contestant in _contestants)
        {
            if (contestant.Playing && contestant.Body is { } body && !TerminatingOrDeleted(body))
                yield return body;
        }
    }

    public int CountPlaying()
    {
        return _contestants.Count(contestant => contestant.Playing);
    }

    public NanoPartyContestant? GetContestant(EntityUid body)
    {
        return TryComp<NanoPartyContestantComponent>(body, out var comp)
            ? _contestants.FirstOrDefault(contestant => contestant.Number == comp.Number && contestant.Body == body)
            : null;
    }

    public void Eliminate(EntityUid body, ProtoId<LocalizedDatasetPrototype> lines, bool gib = false)
    {
        if (GetContestant(body) is not { Playing: true } contestant || _arena is not { } arena)
            return;

        contestant.Status = NanoPartyContestantStatus.Out;
        _outOrder.Add(contestant);
        Watch(contestant, body);

        var ev = new NanoPartyContestantOutEvent(body);
        RaiseLocalEvent(arena, ref ev);

        PlayEverywhere(OutSound);
        Say(lines, ("name", contestant.Name), ("number", contestant.Number));

        if (gib && !TerminatingOrDeleted(body))
            _gibbing.Gib(body);

        UpdateShow();
        UpdateTelevisions();
        CheckRoundEnd();
    }

    public void Finish(EntityUid body)
    {
        if (GetContestant(body) is not { Playing: true } contestant)
            return;

        contestant.Status = NanoPartyContestantStatus.Finished;
        _finishOrder.Add(contestant);
        Watch(contestant, body);
        QueueDel(body);

        PlayEverywhere(FinishSound);
        Say("NanoPartyHostFinish", ("name", contestant.Name), ("number", contestant.Number), ("place", _finishOrder.Count));
        UpdateShow();
        UpdateTelevisions();
        CheckRoundEnd();
    }

    private void OnMobState(Entity<NanoPartyContestantComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState is not (MobState.Critical or MobState.Dead))
            return;

        Eliminate(ent, "NanoPartyHostDeath");
        if (args.NewMobState == MobState.Critical)
            _mobState.ChangeMobState(ent, MobState.Dead);
    }

    private void OnTerminating(Entity<NanoPartyContestantComponent> ent, ref EntityTerminatingEvent args)
    {
        if (_arena is { } arena && !TerminatingOrDeleted(arena.Comp2.Map))
            Eliminate(ent, "NanoPartyHostDeath");
    }

    private void OnGhostAttempt(Entity<NanoPartyContestantComponent> ent, ref GhostAttemptEvent args)
    {
        args.Cancelled = true;
    }

    private void OnSpectatorGhostAttempt(Entity<NanoPartySpectatorComponent> ent, ref GhostAttemptEvent args)
    {
        args.Cancelled = true;
    }

    private void CollectContestants()
    {
        foreach (var contestant in _contestants.ToArray())
        {
            if (!Collect(contestant))
                _contestants.Remove(contestant);
        }

        for (var i = 0; i < _contestants.Count; i++)
        {
            _contestants[i].Number = i + 1;
        }
    }

    private bool Collect(NanoPartyContestant contestant)
    {
        if (!_players.TryGetSessionById(contestant.User, out var session)
            || session.Status != SessionStatus.InGame
            || session.AttachedEntity is not { } attached)
        {
            return false;
        }

        contestant.Name = GetCharacterName(session);
        contestant.Profile = _preferences.TryGetCachedPreferences(session.UserId, out var preferences)
            ? preferences.SelectedCharacter as HumanoidCharacterProfile
            : null;

        if (!_mind.TryGetMind(session, out var mindId, out var mind))
        {
            mindId = _mind.CreateMind(session.UserId, contestant.Name);
            _mind.TransferTo(mindId, attached);
            mind = Comp<MindComponent>(mindId);
        }

        contestant.Mind = mindId;
        if (mind.VisitingEntity != null)
            _mind.UnVisit(mindId, mind);

        if (mind.OwnedEntity is not { } original || TerminatingOrDeleted(original))
            return true;

        if (HasComp<GhostComponent>(original))
        {
            contestant.ReturnTo = Transform(original).Coordinates;
            return true;
        }

        contestant.Original = original;
        if (_mobState.IsDead(original))
            return true;

        if (TryComp<PullableComponent>(original, out var pullable))
            _pulling.TryStopPull(original, pullable);
        if (TryComp<PullerComponent>(original, out var puller)
            && puller.Pulling is { } pulled
            && TryComp<PullableComponent>(pulled, out var pulledComp))
        {
            _pulling.TryStopPull(pulled, pulledComp);
        }

        _buckle.TryUnbuckle(original, original, popup: false);
        if (_container.TryGetContainingContainer(original, out var container))
            contestant.Container = (container.Owner, container.ID);

        _container.TryRemoveFromContainer(original, true);

        var from = Transform(original).Coordinates;
        contestant.ReturnTo = from;
        SpawnAtPosition(FlashId, from);
        _audio.PlayPvs(LeaveSound, from);
        _transform.SetCoordinates(original, new EntityCoordinates(EnsureStorage(), new Vector2(contestant.Number * 2, 0)));
        return true;
    }

    private EntityUid EnsureStorage()
    {
        if (_storage is { } known && Exists(known))
            return known;

        var storage = _map.CreateMap();
        _meta.SetEntityName(storage, Loc.GetString("nanoparty-storage-name"));
        _map.SetPaused(storage, true);
        _storage = storage;
        return storage;
    }

    private List<EntityUid> SpawnBodies(NanoPartyArenaComponent arena)
    {
        var places = arena.GetMarks(SpawnMark).ToList();
        _random.Shuffle(places);

        var bodies = new List<EntityUid>();
        for (var i = 0; i < _contestants.Count; i++)
        {
            var contestant = _contestants[i];
            var body = SpawnBody(contestant, arena.At(places[i % places.Count]));
            contestant.Body = body;
            contestant.Status = NanoPartyContestantStatus.Playing;
            contestant.Camera = SpawnCamera(new EntityCoordinates(body, Vector2.Zero), BodyCameraZoom);
            Hold(body);
            Occupy(contestant, body);
            if (contestant.Spectator is { } spectator)
                QueueDel(spectator);

            contestant.Spectator = null;
            contestant.SpectatorMovesAt = null;
            bodies.Add(body);
        }

        return bodies;
    }

    private EntityUid SpawnBody(NanoPartyContestant contestant, EntityCoordinates where)
    {
        EntityUid body;
        if (contestant.Original is { } original
            && HasComp<HumanoidProfileComponent>(original)
            && _cloning.TryCloning(original, _transform.ToMapCoordinates(where), DoubleSettings, out var clone))
        {
            body = clone.Value;
            _transform.SetCoordinates(body, where);
        }
        else
        {
            body = _spawning.SpawnPlayerMob(where, null, contestant.Profile ?? new HumanoidCharacterProfile(), null);
        }

        EnsureComp<BreathingImmunityComponent>(body);
        RemComp<BarotraumaComponent>(body);
        RemComp<TemperatureDamageComponent>(body);
        RemComp<TemperatureSpeedComponent>(body);
        RemComp<MindExaminableComponent>(body);

        _meta.SetEntityName(body, contestant.Name);
        EnsureComp<NanoPartyContestantComponent>(body).Number = contestant.Number;
        _spawning.EquipStartingGear(body, Gear, raiseEvent: false);
        return body;
    }

    private void Hold(EntityUid body)
    {
        if (!TerminatingOrDeleted(body))
            EnsureComp<BlockMovementComponent>(body);
    }

    private void Release(EntityUid body)
    {
        if (RemComp<BlockMovementComponent>(body))
            _blocker.UpdateCanMove(body);
    }

    private void Occupy(NanoPartyContestant contestant, EntityUid target)
    {
        if (!TryComp<MindComponent>(contestant.Mind, out var mind))
            return;

        if (mind.VisitingEntity != null)
            _mind.UnVisit(contestant.Mind, mind);

        _mind.Visit(contestant.Mind, target, mind);
    }

    private void Watch(NanoPartyContestant contestant, EntityUid body)
    {
        var spectator = Spawn(SpectatorId, _transform.GetMapCoordinates(body));
        contestant.Spectator = spectator;
        contestant.SpectatorMovesAt = _timing.CurTime + SpectatorDelay;
        Occupy(contestant, spectator);
    }

    private void UpdateSpectators()
    {
        if (_arena is not { } arena)
            return;

        foreach (var contestant in _contestants)
        {
            if (contestant.SpectatorMovesAt is not { } time || _timing.CurTime < time || contestant.Spectator is not { } spectator)
                continue;

            contestant.SpectatorMovesAt = null;
            if (Exists(spectator) && Exists(arena.Comp2.Camera))
                _transform.SetCoordinates(spectator, new EntityCoordinates(arena.Comp2.Camera, Vector2.Zero));
        }
    }

    private void ReturnContestants(Func<NanoPartyContestant, bool> returns)
    {
        foreach (var contestant in _contestants)
        {
            if (contestant.Original is { } original && !TerminatingOrDeleted(original) && contestant.ReturnTo is { } place)
            {
                if (returns(contestant))
                    PutBack(contestant, original, place);
                else
                    Erase(contestant, original);
            }

            Leave(contestant);
        }
    }

    private EntityCoordinates GetReturnPlace(EntityCoordinates? place)
    {
        return place is { } known && known.IsValid(EntityManager) && !TerminatingOrDeleted(known.EntityId)
            ? known
            : _ticker.GetObserverSpawnPoint();
    }

    private void PutBack(NanoPartyContestant contestant, EntityUid original, EntityCoordinates place)
    {
        _transform.SetCoordinates(original, GetReturnPlace(place));
        _transform.AttachToGridOrMap(original);
        if (contestant.Container is { } container)
            PutInside(original, container.Owner, container.Id);

        var arrived = _transform.GetMoverCoordinates(original);
        SpawnAtPosition(FlashId, arrived);
        _audio.PlayPvs(ArriveSound, arrived);
    }

    private void PutInside(EntityUid original, EntityUid owner, string id)
    {
        if (TerminatingOrDeleted(owner) || !_container.TryGetContainer(owner, id, out var container))
            return;

        // These set the occupant up on their own, a bare insert would leave a pilot without controls.
        if (TryComp<MechComponent>(owner, out var mech) && container == mech.PilotSlot)
        {
            _mech.TryInsert(owner, original, mech);
        }
        else if (TryComp<CryoPodComponent>(owner, out var pod) && container == pod.BodyContainer)
        {
            _cryoPod.InsertBody(owner, original, pod);
        }
        else if (TryComp<EntityStorageComponent>(owner, out var storage) && container == storage.Contents)
        {
            if (_entityStorage.CanInsert(original, owner, storage))
                _entityStorage.Insert(original, owner, storage);
        }
        else
        {
            _container.Insert(original, container);
        }
    }

    private void Erase(NanoPartyContestant contestant, EntityUid original)
    {
        _adminLog.Add(LogType.AdminCommands, LogImpact.High,
            $"{contestant.Name} lost NanoParty and was removed from the round");
        Leave(contestant);
        if (TryComp<MindComponent>(contestant.Mind, out var mind))
            _ghost.SpawnGhost((contestant.Mind, mind), GetReturnPlace(contestant.ReturnTo));

        QueueDel(original);
    }

    private void Leave(NanoPartyContestant contestant)
    {
        if (!TryComp<MindComponent>(contestant.Mind, out var mind))
            return;

        if (mind.VisitingEntity != null)
            _mind.UnVisit(contestant.Mind, mind);

        if (contestant.Spectator is { } spectator)
            QueueDel(spectator);

        contestant.Spectator = null;
        if (mind.OwnedEntity is not { } owned
            || TerminatingOrDeleted(owned)
            || HasComp<NanoPartyContestantComponent>(owned)
            || HasComp<NanoPartySpectatorComponent>(owned))
            _ghost.SpawnGhost((contestant.Mind, mind), GetReturnPlace(contestant.ReturnTo));
    }
}
