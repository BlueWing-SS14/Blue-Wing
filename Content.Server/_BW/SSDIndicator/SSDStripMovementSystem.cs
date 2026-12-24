using Content.Server.Ghost.Roles.Components;
using Content.Shared._BW.SSDIndicator;
using Content.Shared.ActionBlocker;
using Content.Shared.Bed.Sleep;
using Content.Shared.Buckle;
using Content.Shared.Buckle.Components;
using Content.Shared.CombatMode;
using Content.Shared.Cuffs.Components;
using Content.Shared.GameTicking;
using Content.Shared.Ghost.Components;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.NPC;
using Content.Shared.SSDIndicator;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._BW.SSDIndicator;

public sealed partial class SSDStripMovementSystem : EntitySystem
{
    private const float MaxStripWalkDistance = 2f;
    private const float MaxStripWalkDistanceSquared = MaxStripWalkDistance * MaxStripWalkDistance;

    private static readonly Direction[] MovementDirections =
    [
        Direction.North,
        Direction.South,
        Direction.East,
        Direction.West
    ];

    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private ActionBlockerSystem _actionBlocker = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedBuckleSystem _buckle = default!;
    [Dependency] private SharedCombatModeSystem _combat = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedMeleeWeaponSystem _melee = default!;
    [Dependency] private SharedMoverController _mover = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private readonly Dictionary<EntityUid, StripStep> _stripSteps = new();
    private readonly List<EntityUid> _finishedSteps = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SSDIndicatorComponent, SSDStripAttemptedEvent>(OnSSDStripAttempted);
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _finishedSteps.Clear();

        foreach (var (uid, step) in _stripSteps)
        {
            if (ShouldContinueStripStep(uid, step))
                continue;

            StopStripStep(uid, step);
            _finishedSteps.Add(uid);
        }

        foreach (var uid in _finishedSteps)
        {
            _stripSteps.Remove(uid);
        }
    }

    private void OnPlayerAttached(PlayerAttachedEvent args)
    {
        CancelStripStep(args.Entity);
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        _stripSteps.Clear();
        _finishedSteps.Clear();
    }

    private void OnSSDStripAttempted(Entity<SSDIndicatorComponent> ent, ref SSDStripAttemptedEvent args)
    {
        if (IsStripBypassed(args.User) || !CanReactToStrip(ent))
            return;

        if (TryComp<BuckleComponent>(ent, out var buckle) && buckle.Buckled)
        {
            if (_buckle.CanUnbuckle(ent.Owner, ent.Owner, popup: false))
                _buckle.Unbuckle((ent.Owner, buckle), null);
        }

        TryPunchStripper(ent.Owner, args.User);

        if ((buckle == null || !buckle.Buckled) &&
            TryComp<InputMoverComponent>(ent, out var mover) &&
            _actionBlocker.CanMove(ent.Owner))
        {
            var xform = Transform(ent.Owner);
            var startCoordinates = xform.GridUid is { } gridUid
                ? _transform.WithEntityId(xform.Coordinates, gridUid)
                : xform.Coordinates;

            StartStripStep((ent.Owner, mover), args.Duration, startCoordinates);
        }
    }

    private bool IsStripBypassed(EntityUid uid)
        => HasComp<BypassInteractionChecksComponent>(uid) ||
           TryComp<GhostComponent>(uid, out var ghost) && ghost.CanGhostInteract;

    private bool CanReactToStrip(Entity<SSDIndicatorComponent> ent)
    {
        var uid = ent.Owner;
        if (!ent.Comp.IsSSD || Paused(uid))
            return false;

        if (HasComp<ActiveNPCComponent>(uid) ||
            TryComp<GhostRoleComponent>(uid, out var ghostRole) && !ghostRole.Taken)
        {
            return false;
        }

        if (_mobState.IsIncapacitated(uid) ||
            HasComp<SleepingComponent>(uid) ||
            HasComp<StunnedComponent>(uid) ||
            _container.IsEntityInContainer(uid))
        {
            return false;
        }

        if (TryComp<CuffableComponent>(uid, out var cuffs) && cuffs.CuffedHandCount > 0)
            return false;

        return true;
    }

    private void TryPunchStripper(EntityUid uid, EntityUid user)
    {
        if (uid == user ||
            !TryComp<MeleeWeaponComponent>(uid, out var melee) ||
            !TryComp<CombatModeComponent>(uid, out var combat))
        {
            return;
        }

        if (melee.NextAttack > _timing.CurTime ||
            !_actionBlocker.CanAttack(uid, user, (uid, melee)) ||
            !_melee.InRange(uid, user, melee.Range, null, out _))
        {
            return;
        }

        if (TryComp<HandsComponent>(uid, out var hands) &&
            _hands.TryGetActiveItem((uid, hands), out _) &&
            !_hands.TryDrop((uid, hands), checkActionBlocker: false))
        {
            return;
        }

        var wasInCombatMode = combat.IsInCombatMode;
        _combat.SetInCombatMode(uid, true, combat);
        _melee.AttemptLightAttack(uid, uid, melee, user);
        _combat.SetInCombatMode(uid, wasInCombatMode, combat);

        if (melee.Attacking)
        {
            melee.Attacking = false;
            DirtyField(uid, melee, nameof(MeleeWeaponComponent.Attacking));
        }
    }

    private void StartStripStep(Entity<InputMoverComponent> ent, TimeSpan duration, EntityCoordinates startCoordinates)
    {
        var previousWalkButtonEnabled = _stripSteps.TryGetValue(ent.Owner, out var existingStep)
            ? existingStep.PreviousWalkButtonEnabled
            : (ent.Comp.HeldMoveButtons & MoveButtons.Walk) != 0;

        foreach (var movementDirection in MovementDirections)
        {
            _mover.SetVelocityDirection(ent, movementDirection, 0, false);
        }

        var walkButtonEnabled = !ent.Comp.DefaultSprinting;
        var direction = GetRandomDirection();
        _mover.SetSprinting(ent, 0, walkButtonEnabled);
        _mover.SetVelocityDirection(ent, direction, 0, true);
        _stripSteps[ent.Owner] = new StripStep(direction, previousWalkButtonEnabled, _timing.CurTime + duration, startCoordinates);
    }

    private bool ShouldContinueStripStep(EntityUid uid, StripStep step)
    {
        if (_timing.CurTime >= step.EndTime ||
            !HasComp<InputMoverComponent>(uid) ||
            !TryComp<SSDIndicatorComponent>(uid, out var ssd) ||
            !CanReactToStrip((uid, ssd)) ||
            !_actionBlocker.CanMove(uid))
        {
            return false;
        }

        var xform = Transform(uid);
        var startMapCoords = _transform.ToMapCoordinates(step.StartCoordinates);
        var currentMapCoords = _transform.GetMapCoordinates(uid, xform);

        if (startMapCoords.MapId == MapId.Nullspace ||
            currentMapCoords.MapId != startMapCoords.MapId)
        {
            return false;
        }

        return (currentMapCoords.Position - startMapCoords.Position).LengthSquared() < MaxStripWalkDistanceSquared;
    }

    private void CancelStripStep(EntityUid uid)
    {
        if (_stripSteps.Remove(uid, out var step))
            StopStripStep(uid, step);
    }

    private void StopStripStep(EntityUid uid, StripStep step)
    {
        if (!TryComp<InputMoverComponent>(uid, out var mover))
            return;

        _mover.SetVelocityDirection((uid, mover), step.Direction, ushort.MaxValue, false);
        _mover.SetSprinting((uid, mover), ushort.MaxValue, step.PreviousWalkButtonEnabled);
    }

    private Direction GetRandomDirection()
        => MovementDirections[_random.Next(MovementDirections.Length)];

    private readonly record struct StripStep(
        Direction Direction,
        bool PreviousWalkButtonEnabled,
        TimeSpan EndTime,
        EntityCoordinates StartCoordinates);
}
