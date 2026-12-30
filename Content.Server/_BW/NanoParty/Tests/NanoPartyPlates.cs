using System.Linq;
using System.Numerics;
using Content.Shared._BW.NanoParty;
using Content.Shared.Chasm;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._BW.NanoParty.Tests;

[RegisterComponent]
public sealed partial class NanoPartyPlatesComponent : Component
{
    public const int PlateSize = 2;

    [DataField]
    public EntProtoId Plate = "BWNanoPartyPlate";

    [DataField]
    public EntProtoId Pit = "BWNanoPartyPit";

    [DataField]
    public int Shuffles = 3;

    [DataField]
    public float RestTime = 1.6f;

    [DataField]
    public float ShuffleTime = 0.8f;

    [DataField]
    public float ChoiceTime = 3.4f;

    [DataField]
    public float MinChoiceTime = 1.7f;

    [DataField]
    public float ChoiceStep = 0.25f;

    [DataField]
    public float FallTime = 2.2f;

    [DataField]
    public int LostPlates = 3;

    [DataField]
    public int MinPlates = 6;

    [DataField]
    public SoundSpecifier ShuffleSound = new SoundPathSpecifier("/Audio/Machines/quickbeep.ogg");

    [DataField]
    public SoundSpecifier ChoiceSound = new SoundPathSpecifier("/Audio/Machines/twobeep.ogg");

    [DataField]
    public SoundSpecifier FallSound = new SoundPathSpecifier("/Audio/Machines/blastdoor.ogg");

    [ViewVariables]
    public NanoPartyPlatesPhase Phase;

    [ViewVariables]
    public TimeSpan NextPhase;

    [ViewVariables]
    public int Shuffled;

    [ViewVariables]
    public int Cycle;

    [ViewVariables]
    public NanoPartyPlateState Safe;

    [ViewVariables]
    public EntityUid PitEntity;

    [ViewVariables]
    public readonly Dictionary<Vector2i, NanoPartyPlate> Plates = [];

    [ViewVariables]
    public readonly List<EntityUid> Signs = [];
}

public enum NanoPartyPlatesPhase : byte
{
    Rest,
    Shuffle,
    Choice,
    Fall,
}

public sealed class NanoPartyPlate(EntityUid uid)
{
    public readonly EntityUid Uid = uid;
    public NanoPartyPlateState State;
    public bool Lost;
}

public sealed partial class NanoPartyPlatesSystem : NanoPartyRuleSystem<NanoPartyPlatesComponent>
{
    private const float Footing = 0.18f;

    private static readonly NanoPartyPlateState[] Symbols =
    [
        NanoPartyPlateState.Cross,
        NanoPartyPlateState.Square,
        NanoPartyPlateState.Circle,
    ];

    [Dependency] private ChasmSystem _chasm = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;

    protected override void Built(Entity<NanoPartyPlatesComponent, NanoPartyArenaComponent> ent, IReadOnlyList<EntityUid> contestants)
    {
        var (_, rule, arena) = ent;
        var tiles = arena.GetMarks('P').Concat(arena.GetMarks(NanoPartySystem.SpawnMark)).ToList();
        foreach (var key in tiles.Select(GetKey).Distinct())
        {
            var center = new Vector2(key.X + 0.5f, key.Y + 0.5f) * NanoPartyPlatesComponent.PlateSize + Vector2.One;
            rule.Plates[key] = new NanoPartyPlate(SpawnAtPosition(rule.Plate, arena.At(center)));
        }

        rule.PitEntity = SpawnAtPosition(rule.Pit, arena.At(tiles[0]));
        var signs = EntityQueryEnumerator<NanoPartySignComponent, TransformComponent>();
        while (signs.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.MapUid == arena.Map)
                rule.Signs.Add(uid);
        }
    }

    protected override void Started(Entity<NanoPartyPlatesComponent, NanoPartyArenaComponent> ent)
    {
        Switch(ent.Comp1, NanoPartyPlatesPhase.Rest, ent.Comp1.RestTime);
    }

    protected override void Tick(Entity<NanoPartyPlatesComponent, NanoPartyArenaComponent> ent, float frameTime)
    {
        var rule = ent.Comp1;
        if (Timing.CurTime >= rule.NextPhase)
            Advance(rule);

        Drop(rule);
    }

    private static Vector2i GetKey(Vector2i tile)
    {
        return GetKey(new Vector2(tile.X + 0.5f, tile.Y + 0.5f));
    }

    private static Vector2i GetKey(Vector2 position)
    {
        return ((position - Vector2.One) / NanoPartyPlatesComponent.PlateSize).Floored();
    }

    private void Switch(NanoPartyPlatesComponent rule, NanoPartyPlatesPhase phase, float seconds)
    {
        rule.Phase = phase;
        rule.NextPhase = Timing.CurTime + TimeSpan.FromSeconds(seconds);
    }

    private void Advance(NanoPartyPlatesComponent rule)
    {
        switch (rule.Phase)
        {
            case NanoPartyPlatesPhase.Rest:
                rule.Shuffled = 0;
                Shuffle(rule);
                break;
            case NanoPartyPlatesPhase.Shuffle when rule.Shuffled < rule.Shuffles:
                Shuffle(rule);
                break;
            case NanoPartyPlatesPhase.Shuffle:
                Choose(rule);
                break;
            case NanoPartyPlatesPhase.Choice:
                Fall(rule);
                break;
            case NanoPartyPlatesPhase.Fall:
                Restore(rule);
                break;
        }
    }

    private void Shuffle(NanoPartyPlatesComponent rule)
    {
        rule.Shuffled++;
        Paint(rule);
        Show(rule, Random.Pick(Symbols));
        Party.PlayEverywhere(rule.ShuffleSound);
        Switch(rule, NanoPartyPlatesPhase.Shuffle, rule.ShuffleTime);
    }

    private void Choose(NanoPartyPlatesComponent rule)
    {
        Paint(rule);
        rule.Safe = Random.Pick(Symbols);
        Show(rule, rule.Safe);
        Party.PlayEverywhere(rule.ChoiceSound);
        Party.SetSignal(Loc.GetString("nanoparty-signal-plates",
            ("symbol", Loc.GetString($"nanoparty-symbol-{rule.Safe.ToString().ToLowerInvariant()}"))));
        Switch(rule, NanoPartyPlatesPhase.Choice, Math.Max(rule.MinChoiceTime, rule.ChoiceTime - rule.Cycle * rule.ChoiceStep));
    }

    private void Fall(NanoPartyPlatesComponent rule)
    {
        foreach (var plate in rule.Plates.Values)
        {
            if (!plate.Lost && plate.State != rule.Safe)
                Set(plate, NanoPartyPlateState.Down);
        }

        Party.PlayEverywhere(rule.FallSound);
        Switch(rule, NanoPartyPlatesPhase.Fall, rule.FallTime);
    }

    private void Restore(NanoPartyPlatesComponent rule)
    {
        rule.Cycle++;
        var fallen = rule.Plates.Values.Where(plate => !plate.Lost && plate.State == NanoPartyPlateState.Down).ToList();
        Random.Shuffle(fallen);

        var left = rule.Plates.Values.Count(plate => !plate.Lost);
        var lost = Math.Clamp(left - rule.MinPlates, 0, rule.LostPlates);
        foreach (var plate in fallen.Take(lost))
        {
            plate.Lost = true;
        }

        foreach (var plate in rule.Plates.Values)
        {
            if (!plate.Lost)
                Set(plate, NanoPartyPlateState.Blank);
        }

        Show(rule, NanoPartyPlateState.Blank);
        Party.SetSignal(null);
        Switch(rule, NanoPartyPlatesPhase.Rest, rule.RestTime);
    }

    private void Paint(NanoPartyPlatesComponent rule)
    {
        var plates = rule.Plates.Values.Where(plate => !plate.Lost).ToList();
        Random.Shuffle(plates);
        for (var i = 0; i < plates.Count; i++)
        {
            Set(plates[i], Symbols[i % Symbols.Length]);
        }
    }

    private void Show(NanoPartyPlatesComponent rule, NanoPartyPlateState state)
    {
        foreach (var sign in rule.Signs)
        {
            _appearance.SetData(sign, NanoPartyVisuals.Plate, state);
        }
    }

    private void Set(NanoPartyPlate plate, NanoPartyPlateState state)
    {
        plate.State = state;
        _appearance.SetData(plate.Uid, NanoPartyVisuals.Plate, state);
    }

    private void Drop(NanoPartyPlatesComponent rule)
    {
        foreach (var body in Party.GetPlaying().ToArray())
        {
            if (HasComp<ChasmFallingComponent>(body) || IsHeld(rule, Where(body)))
                continue;

            _chasm.StartFalling(rule.PitEntity, body, playEmote: false);
            Party.Eliminate(body, "NanoPartyHostFall");
        }
    }

    private static bool IsHeld(NanoPartyPlatesComponent rule, Vector2 position)
    {
        for (var x = -1; x <= 1; x++)
        {
            for (var y = -1; y <= 1; y++)
            {
                var key = GetKey(position + new Vector2(x, y) * Footing);
                if (!rule.Plates.TryGetValue(key, out var plate) || !plate.Lost && plate.State != NanoPartyPlateState.Down)
                    return true;
            }
        }

        return false;
    }
}
