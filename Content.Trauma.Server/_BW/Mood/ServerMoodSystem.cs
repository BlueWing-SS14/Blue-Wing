using System.Linq;
using System.Text;
using Content.Goobstation.Common.Traits;
using Content.Goobstation.Shared.StationRadio.Components;
using Content.Medical.Common.Vomiting;
using Content.Server.Body.Systems;
using Content.Server.Instruments;
using Content.Server.Sound;
using Content.Shared._BW.Kitchen;
using Content.Shared.FixedPoint;
using Content.Shared.Alert;
using Content.Shared.Atmos.Components;
using Content.Shared.Atmos.Rotting;
using Content.Shared.Audio.Jukebox;
using Content.Shared.Bed.Components;
using Content.Shared.Bed.Sleep;
using Content.Shared.Buckle.Components;
using Content.Shared.CCVar;
using Content.Shared.Chat;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.CombatMode;
using Content.Shared.Cuffs.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Examine;
using Content.Shared.Eye.Blinding.Components;
using Content.Shared.Humanoid;
using Content.Shared.Interaction.Components;
using Content.Shared.Instruments;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Nutrition;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Nutrition.Prototypes;
using Content.Shared.Power.EntitySystems;
using Content.Shared.Slippery;
using Content.Shared.Smoking;
using Content.Shared.StatusEffectNew;
using Content.Shared.Traits.Assorted;
using Content.Trauma.Common.Reagents;
using Content.Trauma.Shared._BW.Mood;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Trauma.Server._BW.Mood;

public sealed partial class ServerMoodSystem : MoodSystem
{
    [Dependency] private AlertsSystem _alerts = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private ISharedChatManager _chat = default!;
    [Dependency] private ISharedPlayerManager _player = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private MobThresholdSystem _threshold = default!;
    [Dependency] private SatiationSystem _satiation = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedCombatModeSystem _combat = default!;
    [Dependency] private SharedPowerReceiverSystem _power = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private EntityQuery<BlindableComponent> _blindableQuery = default!;
    [Dependency] private EntityQuery<BuckleComponent> _buckleQuery = default!;
    [Dependency] private EntityQuery<CreamPiedComponent> _creamPiedQuery = default!;
    [Dependency] private EntityQuery<CuffableComponent> _cuffableQuery = default!;
    [Dependency] private EntityQuery<DeafComponent> _deafQuery = default!;
    [Dependency] private EntityQuery<EdibleComponent> _edibleQuery = default!;
    [Dependency] private EntityQuery<FlammableComponent> _flammableQuery = default!;
    [Dependency] private EntityQuery<HealOnBuckleComponent> _bedQuery = default!;
    [Dependency] private EntityQuery<HumanoidProfileComponent> _humanoidQuery = default!;
    [Dependency] private EntityQuery<MoodComponent> _query = default!;
    [Dependency] private EntityQuery<MoodItemComponent> _itemQuery = default!;
    [Dependency] private EntityQuery<RottingComponent> _rottingQuery = default!;
    [Dependency] private EntityQuery<SatiationComponent> _satiationQuery = default!;
    [Dependency] private EntityQuery<SmokableComponent> _smokableQuery = default!;

    private static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MinRestTime = TimeSpan.FromMinutes(1);
    private const float WitnessRange = 8f;
    private const float MusicRange = 8f;
    private const string MaskSlot = "mask";

    private const float LightDamage = 0.1f;
    private const float ModerateDamage = 0.35f;
    private const float HeavyDamage = 0.7f;

    private static readonly ProtoId<AlertPrototype> MoodAlert = "Mood";

    private static readonly ProtoId<MoodEffectPrototype> Starving = "MoodStarving";
    private static readonly ProtoId<MoodEffectPrototype> Parched = "MoodParched";
    private static readonly ProtoId<MoodEffectPrototype> HealthLight = "MoodHealthLight";
    private static readonly ProtoId<MoodEffectPrototype> HealthModerate = "MoodHealthModerate";
    private static readonly ProtoId<MoodEffectPrototype> HealthHeavy = "MoodHealthHeavy";
    private static readonly ProtoId<MoodEffectPrototype> Handcuffed = "MoodHandcuffed";
    private static readonly ProtoId<MoodEffectPrototype> OnFire = "MoodOnFire";
    private static readonly ProtoId<MoodEffectPrototype> CreamPied = "MoodCreamPied";
    private static readonly ProtoId<MoodEffectPrototype> Attacked = "MoodAttacked";
    private static readonly ProtoId<MoodEffectPrototype> Defeated = "MoodDefeated";
    private static readonly ProtoId<MoodEffectPrototype> Victorious = "MoodVictorious";
    private static readonly ProtoId<MoodEffectPrototype> WitnessedDeath = "MoodWitnessedDeath";
    private static readonly ProtoId<MoodEffectPrototype> Suffocating = "MoodSuffocating";
    private static readonly ProtoId<MoodEffectPrototype> Slipped = "MoodSlipped";
    private static readonly ProtoId<MoodEffectPrototype> Vomited = "MoodVomited";
    private static readonly ProtoId<MoodEffectPrototype> Hugged = "MoodHugged";
    private static readonly ProtoId<MoodEffectPrototype> PetAnimal = "MoodPetAnimal";
    private static readonly ProtoId<MoodEffectPrototype> TastyDrink = "MoodTastyDrink";
    private static readonly ProtoId<MoodEffectPrototype> AwfulFood = "MoodAwfulFood";
    private static readonly ProtoId<MoodEffectPrototype> RealMeat = "MoodRealMeat";
    private static readonly ProtoId<MoodEffectPrototype> SynthMeat = "MoodSynthMeat";
    private static readonly ProtoId<MoodEffectPrototype> Music = "MoodMusic";
    private static readonly ProtoId<MoodEffectPrototype> Rested = "MoodRested";
    private static readonly ProtoId<MoodEffectPrototype> Smoking = "MoodSmoking";
    private static readonly ProtoId<MoodEffectPrototype> SavedLife = "MoodSavedLife";
    private static readonly ProtoId<MoodEffectPrototype> Revived = "MoodRevived";

    private static readonly ProtoId<ReagentGroupPrototype>[] DrinkGroups = ["AlcoholicDrinks", "NonAlcoholicDrinks"];
    private static readonly ProtoId<ReagentPrototype>[] PlainDrinks = ["Water", "SodaWater", "Mopwata"];

    private static readonly SatiationValue StarvingThreshold = "Starving";
    private static readonly SatiationValue ParchedThreshold = "Parched";

    private readonly HashSet<Entity<MoodComponent>> _witnesses = new();
    private readonly List<MapCoordinates> _music = new();
    private TimeSpan _nextMusicUpdate;
    private bool _enabled;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<MoodComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<MoodComponent, DamageChangedEvent>(OnDamageChanged);
        SubscribeLocalEvent<MoodComponent, SuffocationEvent>(OnSuffocation);
        SubscribeLocalEvent<MoodComponent, VomitedEvent>(OnVomited);
        SubscribeLocalEvent<MoodComponent, IngestingEvent>(OnIngesting);
        SubscribeLocalEvent<MoodComponent, SleepStateChangedEvent>(OnSleepStateChanged);
        SubscribeLocalEvent<MoodComponent, BuckledEvent>(OnBuckled);
        SubscribeLocalEvent<MoodComponent, UnbuckledEvent>(OnUnbuckled);
        SubscribeLocalEvent<MoodItemComponent, UseInHandEvent>(OnUseInHand, after: [typeof(EmitSoundSystem)]);
        SubscribeLocalEvent<MoodItemComponent, MealCookedEvent>(OnMealCooked);
        SubscribeLocalEvent<SlipperyComponent, SlipEvent>(OnSlip);
        SubscribeLocalEvent<InteractionPopupComponent, InteractionSuccessEvent>(OnInteractionSuccess);

        Subs.CVar(_cfg, BWCVars.MoodEnabled, OnEnabledChanged, true);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        if (now >= _nextMusicUpdate)
        {
            _nextMusicUpdate = now + UpdateInterval;
            UpdateMusic();
        }

        var query = EntityQueryEnumerator<MoodComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (now >= comp.NextUpdate)
                Refresh((uid, comp));
        }
    }

    public override void AddEffect(Entity<MoodComponent?> ent, ProtoId<MoodEffectPrototype> effect)
    {
        if (!_query.Resolve(ent, ref ent.Comp, false) || _mobState.IsDead(ent))
            return;

        ent.Comp.Effects[effect] = _timing.CurTime + ProtoMan.Index(effect).Duration;
        ent.Comp.NextUpdate = TimeSpan.Zero;
    }

    public void Refresh(Entity<MoodComponent> ent)
    {
        var now = _timing.CurTime;
        ent.Comp.NextUpdate = now + UpdateInterval;
        ent.Comp.Conditions.Clear();

        foreach (var (effect, end) in ent.Comp.Effects)
        {
            if (now >= end)
                ent.Comp.Effects.Remove(effect);
        }

        if (_mobState.IsDead(ent))
        {
            SetLevel(ent, NeutralLevel);
            _alerts.ClearAlert(ent.Owner, MoodAlert);
            return;
        }

        AddConditions(ent);

        var mood = ent.Comp.BaseMood;
        foreach (var effect in ActiveEffects(ent.Comp))
        {
            mood += ProtoMan.Index(effect).Change;
        }

        SetLevel(ent, Math.Clamp(ent.Comp.LevelThresholds.Count(x => mood >= x) + WorstLevel, WorstLevel, BestLevel));
        _alerts.ShowAlert(ent.Owner, MoodAlert, (short) ent.Comp.Level);
    }

    protected override void ShowMood(Entity<MoodComponent> ent)
    {
        if (!_player.TryGetSessionByEntity(ent, out var session))
            return;

        Refresh(ent);

        var text = GetMoodText(ent);
        _chat.ChatMessageToOne(ChatChannel.Emotes,
            FormattedMessage.RemoveMarkupPermissive(text),
            text,
            EntityUid.Invalid,
            false,
            session.Channel);
    }

    public string GetMoodText(MoodComponent comp)
    {
        var level = Loc.GetString($"mood-level-{comp.Level}");
        var message = new StringBuilder(Loc.GetString("mood-show-level", ("level", level)));
        var sign = comp.Level > NeutralLevel ? -1 : 1;
        var effects = ActiveEffects(comp)
            .Select(x => ProtoMan.Index(x))
            .OrderBy(x => x.Change * sign)
            .ToList();

        if (effects.Count == 0)
            message.Append(' ').Append(Loc.GetString("mood-show-empty"));

        foreach (var effect in effects)
        {
            var reason = effect.Change < 0 ? "mood-show-negative" : "mood-show-positive";
            message.Append(' ').Append(Loc.GetString(reason, ("text", Loc.GetString(effect.Description))));
        }

        return message.ToString();
    }

    private static IEnumerable<ProtoId<MoodEffectPrototype>> ActiveEffects(MoodComponent comp)
    {
        return comp.Conditions.Concat(comp.Effects.Keys);
    }

    private void SetLevel(Entity<MoodComponent> ent, int level)
    {
        if (ent.Comp.Level == level)
            return;

        ent.Comp.Level = level;
        Dirty(ent);
    }

    private void AddConditions(Entity<MoodComponent> ent)
    {
        var conditions = ent.Comp.Conditions;

        if (_satiationQuery.TryComp(ent, out var satiation))
        {
            if (_satiation.IsValueInRange((ent, satiation), SatiationSystem.Hunger, below: StarvingThreshold))
                conditions.Add(Starving);

            if (_satiation.IsValueInRange((ent, satiation), SatiationSystem.Thirst, below: ParchedThreshold))
                conditions.Add(Parched);
        }

        if (GetHealthEffect(ent) is { } health)
            conditions.Add(health);

        if (_cuffableQuery.TryComp(ent, out var cuffable) && !cuffable.CanStillInteract)
            conditions.Add(Handcuffed);

        if (_flammableQuery.TryComp(ent, out var flammable) && flammable.OnFire)
            conditions.Add(OnFire);

        if (_creamPiedQuery.TryComp(ent, out var creamPied) && creamPied.CreamPied)
            conditions.Add(CreamPied);

        if (_inventory.TryGetSlotEntity(ent, MaskSlot, out var mask) &&
            _smokableQuery.TryComp(mask, out var smokable) &&
            smokable.State == SmokableState.Lit)
            conditions.Add(Smoking);
    }

    private void UpdateMusic()
    {
        _music.Clear();

        var instruments = EntityQueryEnumerator<ActiveInstrumentComponent, InstrumentComponent>();
        while (instruments.MoveNext(out var uid, out _, out var instrument))
        {
            if (!instrument.Playing)
                continue;

            // Starting the renderer alone is silent. Band members follow the leader's notes.
            var lastNote = instrument.LastNoteAt;
            if (instrument.Master is { } master)
            {
                if (!HasComp<ActiveInstrumentComponent>(master) ||
                    !TryComp<InstrumentComponent>(master, out var leader) || !leader.Playing)
                    continue;

                lastNote = leader.LastNoteAt;
            }

            if (lastNote == null || _timing.CurTime - lastNote.Value > TimeSpan.FromSeconds(2))
                continue;

            _music.Add(_transform.GetMapCoordinates(uid));
        }

        var jukeboxes = EntityQueryEnumerator<JukeboxComponent>();
        while (jukeboxes.MoveNext(out var uid, out var jukebox))
        {
            if (_audio.IsPlaying(jukebox.AudioStream))
                _music.Add(_transform.GetMapCoordinates(uid));
        }

        var players = EntityQueryEnumerator<VinylPlayerComponent>();
        while (players.MoveNext(out var uid, out var player))
        {
            if (_audio.IsPlaying(player.SoundEntity))
                _music.Add(_transform.GetMapCoordinates(uid));
        }

        var radios = EntityQueryEnumerator<StationRadioReceiverComponent>();
        while (radios.MoveNext(out var uid, out var radio))
        {
            if (radio.Active && _audio.IsPlaying(radio.SoundEntity) && _power.IsPowered(uid))
                _music.Add(_transform.GetMapCoordinates(uid));
        }

        if (_music.Count == 0)
            return;

        var query = EntityQueryEnumerator<MoodComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (!_deafQuery.HasComp(uid) && HearsMusic(uid))
                AddEffect((uid, comp), Music);
        }
    }

    private bool HearsMusic(EntityUid uid)
    {
        var position = _transform.GetMapCoordinates(uid);
        foreach (var source in _music)
        {
            if (source.InRange(position, MusicRange))
                return true;
        }

        return false;
    }

    private bool HasTastyDrink(Solution solution)
    {
        var tasty = FixedPoint2.Zero;
        foreach (var (reagent, quantity) in solution.GetReagentPrototypes(ProtoMan))
        {
            if (DrinkGroups.Contains(reagent.Group) && !PlainDrinks.Contains(reagent.ID))
                tasty += quantity;
        }

        // At least 10% of the sip must be an actual drink.
        return tasty > 0 && tasty * 10 >= solution.Volume;
    }

    private ProtoId<MoodEffectPrototype>? GetHealthEffect(EntityUid uid)
    {
        if (_status.TryEffectsWithComp<PainNumbnessStatusEffectComponent>(uid, out _))
            return null;

        var threshold = _threshold.GetLowestThreshold(uid).Float();
        if (threshold <= 0f)
            return null;

        var damage = _damageable.GetTotalDamage(uid).Float() / threshold;
        if (damage >= HeavyDamage)
            return HealthHeavy;

        if (damage >= ModerateDamage)
            return HealthModerate;

        if (damage >= LightDamage)
            return HealthLight;

        return null;
    }

    private bool IsAttack(EntityUid? origin, EntityUid target)
    {
        return origin is { } attacker && attacker != target && _combat.IsInCombatMode(attacker);
    }

    private void TryAddMood(EntityUid uid)
    {
        if (!_enabled || !HasComp<MobStateComponent>(uid) || HasComp<MoodImmuneComponent>(uid))
            return;

        var comp = EnsureComp<MoodComponent>(uid);
        Refresh((uid, comp));
        Dirty(uid, comp);
    }

    private void OnEnabledChanged(bool enabled)
    {
        _enabled = enabled;

        if (enabled)
        {
            foreach (var session in _player.Sessions)
            {
                if (session.AttachedEntity is { } uid)
                    TryAddMood(uid);
            }

            return;
        }

        var query = EntityQueryEnumerator<MoodComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            RemCompDeferred<MoodComponent>(uid);
        }
    }

    private void OnPlayerAttached(PlayerAttachedEvent args)
    {
        TryAddMood(args.Entity);
    }

    private void OnShutdown(Entity<MoodComponent> ent, ref ComponentShutdown args)
    {
        if (!TerminatingOrDeleted(ent))
            _alerts.ClearAlert(ent.Owner, MoodAlert);
    }

    private void OnDamageChanged(Entity<MoodComponent> ent, ref DamageChangedEvent args)
    {
        if (args.DamageIncreased && IsAttack(args.Origin, ent))
            AddEffect(ent.AsNullable(), Attacked);
    }

    private void OnMobStateChanged(MobStateChangedEvent args)
    {
        if (args.OldMobState == MobState.Dead && args.Origin is { } rescuer && rescuer != args.Target)
        {
            AddEffect(args.Target, Revived);
            AddEffect(rescuer, SavedLife);
        }

        if (args.NewMobState <= args.OldMobState)
            return;

        if (args.OldMobState == MobState.Alive && IsAttack(args.Origin, args.Target))
        {
            AddEffect(args.Target, Defeated);

            if (_query.HasComp(args.Target) && _combat.IsInCombatMode(args.Target))
                AddEffect(args.Origin!.Value, Victorious);
        }

        if (args.NewMobState == MobState.Dead && _humanoidQuery.HasComp(args.Target))
            AddWitnesses(args.Target, args.Origin);
    }

    private void AddWitnesses(EntityUid victim, EntityUid? killer)
    {
        _witnesses.Clear();
        _lookup.GetEntitiesInRange(Transform(victim).Coordinates, WitnessRange, _witnesses, LookupFlags.Uncontained);

        foreach (var witness in _witnesses)
        {
            if (witness.Owner == victim ||
                witness.Owner == killer ||
                !_mobState.IsAlive(witness) ||
                _blindableQuery.TryComp(witness, out var blindable) && blindable.IsBlind ||
                !_examine.InRangeUnOccluded(witness.Owner, victim, WitnessRange))
                continue;

            AddEffect(witness.AsNullable(), WitnessedDeath);
        }
    }

    private void OnSuffocation(Entity<MoodComponent> ent, ref SuffocationEvent args)
    {
        AddEffect(ent.AsNullable(), Suffocating);
    }

    private void OnVomited(Entity<MoodComponent> ent, ref VomitedEvent args)
    {
        AddEffect(ent.AsNullable(), Vomited);
    }

    private void OnIngesting(Entity<MoodComponent> ent, ref IngestingEvent args)
    {
        if (args.ForceFed)
            return;

        if (_rottingQuery.HasComp(args.Food))
        {
            AddEffect(ent.AsNullable(), AwfulFood);
            return;
        }

        if (_itemQuery.TryComp(args.Food, out var item) && item.Eaten is { } effect)
            AddEffect(ent.AsNullable(), effect);

        if (_edibleQuery.TryComp(args.Food, out var edible) &&
            edible.Edible == IngestionSystem.Drink &&
            HasTastyDrink(args.Split))
            AddEffect(ent.AsNullable(), TastyDrink);
    }

    private void OnSleepStateChanged(Entity<MoodComponent> ent, ref SleepStateChangedEvent args)
    {
        if (args.FellAsleep)
        {
            ent.Comp.SleepStart = _buckleQuery.TryComp(ent, out var seat) && _bedQuery.HasComp(seat.BuckledTo)
                ? _timing.CurTime
                : null;
            return;
        }

        if (ent.Comp.SleepStart is { } start &&
            _timing.CurTime - start >= MinRestTime &&
            _buckleQuery.TryComp(ent, out var buckle) &&
            _bedQuery.HasComp(buckle.BuckledTo))
            AddEffect(ent.AsNullable(), Rested);

        ent.Comp.SleepStart = null;
    }

    private void OnBuckled(Entity<MoodComponent> ent, ref BuckledEvent args)
    {
        if (HasComp<SleepingComponent>(ent) && _bedQuery.HasComp(args.Strap.Owner))
            ent.Comp.SleepStart = _timing.CurTime;
    }

    private void OnUnbuckled(Entity<MoodComponent> ent, ref UnbuckledEvent args)
    {
        ent.Comp.SleepStart = null;
    }

    private void OnUseInHand(Entity<MoodItemComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled && ent.Comp.Used is { } effect)
            AddEffect(args.User, effect);
    }

    private void OnMealCooked(Entity<MoodItemComponent> ent, ref MealCookedEvent args)
    {
        if (ent.Comp.Eaten == null || args.Meat == MealMeat.None)
            return;

        // A single fake cutlet spoils the whole dish.
        ent.Comp.Eaten = args.Meat.HasFlag(MealMeat.Synthetic) ? SynthMeat : RealMeat;
    }

    private void OnSlip(Entity<SlipperyComponent> ent, ref SlipEvent args)
    {
        AddEffect(args.Slipped, Slipped);
    }

    private void OnInteractionSuccess(Entity<InteractionPopupComponent> ent, ref InteractionSuccessEvent args)
    {
        if (!HasComp<MobStateComponent>(ent.Owner))
            return;

        AddEffect(ent.Owner, Hugged);
        AddEffect(args.User, _humanoidQuery.HasComp(ent) ? Hugged : PetAnimal);
    }
}
