using Content.Shared.Bed.Sleep;
using Content.Shared.Dataset;
using Content.Shared.Examine;
using Content.Shared.Eye.Blinding.Components;
using Content.Shared.Humanoid;
using Content.Shared.IdentityManagement;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Stealth.Components;
using Content.Trauma.Client.Viewcone;
using Content.Trauma.Shared._BW.Mood;
using Robust.Client.Player;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Trauma.Client._BW.Mood;

public sealed partial class ClientMoodSystem : MoodSystem
{
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IOverlayManager _overlays = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private EntityQuery<BlindableComponent> _blindableQuery = default!;
    [Dependency] private EntityQuery<MoodComponent> _query = default!;
    [Dependency] private EntityQuery<SleepingComponent> _sleepingQuery = default!;
    [Dependency] private EntityQuery<SpriteComponent> _spriteQuery = default!;
    [Dependency] private EntityQuery<StealthComponent> _stealthQuery = default!;
    [Dependency] private EntityQuery<ViewconeOccludedComponent> _occludedQuery = default!;

    private static readonly ProtoId<LocalizedDatasetPrototype> BadPerson = "MoodThoughtsBadPerson";
    private static readonly ProtoId<LocalizedDatasetPrototype> BadCorpse = "MoodThoughtsBadCorpse";
    private static readonly ProtoId<LocalizedDatasetPrototype> BadPlace = "MoodThoughtsBadPlace";
    private static readonly ProtoId<LocalizedDatasetPrototype> GoodPerson = "MoodThoughtsGoodPerson";
    private static readonly ProtoId<LocalizedDatasetPrototype> GoodCorpse = "MoodThoughtsGoodCorpse";
    private static readonly ProtoId<LocalizedDatasetPrototype> GoodPlace = "MoodThoughtsGoodPlace";

    private static readonly TimeSpan MinThoughtDelay = TimeSpan.FromSeconds(50);
    private static readonly TimeSpan MaxThoughtDelay = TimeSpan.FromSeconds(140);

    private const float SightRange = 7f;
    private const float MinVisibleAlpha = 0.5f;
    private const float PersonThoughtChance = 0.8f;
    private const float FadeSpeed = 1.5f;

    private readonly HashSet<Entity<HumanoidProfileComponent>> _nearby = new();
    private readonly List<EntityUid> _visible = new();

    private MoodOverlay _overlay = default!;
    private TimeSpan _nextThought;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<LocalPlayerAttachedEvent>(OnPlayerAttached);

        _overlay = new MoodOverlay();
        _overlays.AddOverlay(_overlay);
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _overlays.RemoveOverlay(_overlay);
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        var target = _query.TryComp(_player.LocalEntity, out var comp)
            ? (comp.Level - NeutralLevel) / (float) (BestLevel - NeutralLevel)
            : 0f;

        _overlay.Mood = MathHelper.Lerp(_overlay.Mood, target, MathF.Min(frameTime * FadeSpeed, 1f));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (!_timing.IsFirstTimePredicted ||
            _timing.CurTime < _nextThought ||
            _player.LocalEntity is not { } uid ||
            !_query.TryComp(uid, out var comp) ||
            comp.Level is > BadLevel and < GoodLevel)
            return;

        ScheduleThought();

        if (!_mobState.IsAlive(uid) || _sleepingQuery.HasComp(uid))
            return;

        _popup.PopupEntity(Loc.GetString("mood-thought", ("thought", GetThought(uid, comp.Level))), uid, uid);
    }

    public string GetThought(EntityUid uid, int level)
    {
        var bad = level <= BadLevel;

        if (!_random.Prob(PersonThoughtChance) || PickVisible(uid) is not { } target)
            return Loc.GetString(_random.Pick(ProtoMan.Index(bad ? BadPlace : GoodPlace).Values));

        var dataset = _mobState.IsDead(target)
            ? bad ? BadCorpse : GoodCorpse
            : bad ? BadPerson : GoodPerson;

        return Loc.GetString(_random.Pick(ProtoMan.Index(dataset).Values),
            ("target", Identity.Entity(target, EntityManager, uid)));
    }

    public bool CanSee(EntityUid viewer, EntityUid target)
    {
        return _spriteQuery.TryComp(target, out var sprite) &&
               sprite.Visible &&
               sprite.Color.A >= MinVisibleAlpha &&
               !_occludedQuery.HasComp(target) &&
               !(_stealthQuery.TryComp(target, out var stealth) && stealth.Enabled) &&
               _examine.InRangeUnOccluded(viewer, target, SightRange);
    }

    private EntityUid? PickVisible(EntityUid viewer)
    {
        if (_blindableQuery.TryComp(viewer, out var blindable) && blindable.IsBlind)
            return null;

        _nearby.Clear();
        _visible.Clear();
        _lookup.GetEntitiesInRange(Transform(viewer).Coordinates, SightRange, _nearby, LookupFlags.Uncontained);

        foreach (var target in _nearby)
        {
            if (target.Owner != viewer && CanSee(viewer, target))
                _visible.Add(target);
        }

        return _visible.Count == 0 ? null : _random.Pick(_visible);
    }

    private void OnPlayerAttached(LocalPlayerAttachedEvent args)
    {
        ScheduleThought();
    }

    private void ScheduleThought()
    {
        _nextThought = _timing.CurTime + _random.Next(MinThoughtDelay, MaxThoughtDelay);
    }
}
