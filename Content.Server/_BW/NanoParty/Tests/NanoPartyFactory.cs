using System.Linq;
using Content.Shared._BW.NanoParty;
using Content.Shared.Examine;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._BW.NanoParty.Tests;

public enum NanoPartyPartKind : byte
{
    Frame,
    Barrel,
    Bolt,
}

[RegisterComponent]
public sealed partial class NanoPartyFactoryComponent : Component
{
    [DataField]
    public EntProtoId Bench = "BWNanoPartyBench";

    [DataField]
    public Dictionary<NanoPartyPartKind, EntProtoId> Parts = new()
    {
        [NanoPartyPartKind.Frame] = "BWNanoPartyPartFrame",
        [NanoPartyPartKind.Barrel] = "BWNanoPartyPartBarrel",
        [NanoPartyPartKind.Bolt] = "BWNanoPartyPartBolt",
    };

    [DataField]
    public TimeSpan SupplyTime = TimeSpan.FromSeconds(4);

    [ViewVariables]
    public TimeSpan NextSupply;
}

[RegisterComponent]
public sealed partial class NanoPartyPartComponent : Component
{
    [DataField(required: true)]
    public NanoPartyPartKind Kind;
}

[RegisterComponent]
public sealed partial class NanoPartyBenchComponent : Component
{
    [DataField]
    public EntProtoId Weapon = "WeaponPistolMk58";

    [DataField]
    public SoundSpecifier InsertSound = new SoundPathSpecifier("/Audio/Machines/id_insert.ogg");

    [DataField]
    public SoundSpecifier DoneSound = new SoundPathSpecifier("/Audio/Machines/ding.ogg");

    [ViewVariables]
    public int Number;

    [ViewVariables]
    public string Contestant = string.Empty;

    [ViewVariables]
    public readonly HashSet<NanoPartyPartKind> Parts = [];
}

public sealed partial class NanoPartyFactorySystem : NanoPartyRuleSystem<NanoPartyFactoryComponent>
{
    private static readonly NanoPartyPartKind[] Kinds = Enum.GetValues<NanoPartyPartKind>();

    [Dependency] private MetaDataSystem _meta = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NanoPartyBenchComponent, InteractUsingEvent>(OnInsert);
        SubscribeLocalEvent<NanoPartyBenchComponent, ExaminedEvent>(OnExamined);
    }

    protected override void Built(Entity<NanoPartyFactoryComponent, NanoPartyArenaComponent> ent, IReadOnlyList<EntityUid> contestants)
    {
        var (_, rule, arena) = ent;
        var places = arena.GetMarks('B').ToList();
        Random.Shuffle(places);
        for (var i = 0; i < contestants.Count && i < places.Count; i++)
        {
            if (Party.GetContestant(contestants[i]) is not { } contestant)
                continue;

            var bench = SpawnAtPosition(rule.Bench, arena.At(places[i]));
            var comp = Comp<NanoPartyBenchComponent>(bench);
            comp.Number = contestant.Number;
            comp.Contestant = contestant.Name;
            _meta.SetEntityName(bench, Loc.GetString("nanoparty-bench-name", ("number", contestant.Number), ("name", contestant.Name)));
            Xform.SetCoordinates(contestants[i], arena.At(GetFront(arena, places[i])));
        }

        Supply(rule, arena, contestants.Count);
    }

    protected override void Tick(Entity<NanoPartyFactoryComponent, NanoPartyArenaComponent> ent, float frameTime)
    {
        if (Timing.CurTime < ent.Comp1.NextSupply)
            return;

        ent.Comp1.NextSupply = Timing.CurTime + ent.Comp1.SupplyTime;
        Supply(ent.Comp1, ent.Comp2, Party.CountPlaying());
    }

    private static Vector2i GetFront(NanoPartyArenaComponent arena, Vector2i bench)
    {
        foreach (var way in new[] { Vector2i.Up, Vector2i.Down, Vector2i.Left, Vector2i.Right })
        {
            var tile = bench + way;
            if (arena.GetMarks('.').Contains(tile))
                return tile;
        }

        return bench;
    }

    private void Supply(NanoPartyFactoryComponent rule, NanoPartyArenaComponent arena, int needed)
    {
        var present = Kinds.ToDictionary(kind => kind, _ => 0);
        var query = EntityQueryEnumerator<NanoPartyPartComponent, TransformComponent>();
        while (query.MoveNext(out _, out var part, out var xform))
        {
            if (xform.MapUid == arena.Map)
                present[part.Kind]++;
        }

        var places = arena.GetMarks('p');
        foreach (var kind in Kinds)
        {
            for (var i = present[kind]; i < needed; i++)
            {
                SpawnAtPosition(rule.Parts[kind], arena.At(Random.Pick(places)));
            }
        }
    }

    private void OnInsert(Entity<NanoPartyBenchComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !TryComp<NanoPartyPartComponent>(args.Used, out var part))
            return;

        args.Handled = true;
        if (Party.GetContestant(args.User)?.Number != ent.Comp.Number)
        {
            _popup.PopupEntity(Loc.GetString("nanoparty-bench-foreign"), ent, args.User);
            return;
        }

        if (!ent.Comp.Parts.Add(part.Kind))
        {
            _popup.PopupEntity(Loc.GetString("nanoparty-bench-extra"), ent, args.User);
            return;
        }

        _hands.TryDrop(args.User, args.Used, checkActionBlocker: false);
        QueueDel(args.Used);
        Show(ent);
        if (ent.Comp.Parts.Count < Kinds.Length)
        {
            Audio.PlayPvs(ent.Comp.InsertSound, ent);
            return;
        }

        ent.Comp.Parts.Clear();
        Show(ent);
        var weapon = SpawnAtPosition(ent.Comp.Weapon, Transform(args.User).Coordinates);
        _hands.PickupOrDrop(args.User, weapon);
        Party.PlayEverywhere(ent.Comp.DoneSound);
        Party.Say("NanoPartyHostArmed", ("name", ent.Comp.Contestant));
    }

    private void Show(Entity<NanoPartyBenchComponent> ent)
    {
        _appearance.SetData(ent, NanoPartyVisuals.BenchFrame, ent.Comp.Parts.Contains(NanoPartyPartKind.Frame));
        _appearance.SetData(ent, NanoPartyVisuals.BenchBarrel, ent.Comp.Parts.Contains(NanoPartyPartKind.Barrel));
        _appearance.SetData(ent, NanoPartyVisuals.BenchBolt, ent.Comp.Parts.Contains(NanoPartyPartKind.Bolt));
    }

    private void OnExamined(Entity<NanoPartyBenchComponent> ent, ref ExaminedEvent args)
    {
        var missing = Kinds
            .Where(kind => !ent.Comp.Parts.Contains(kind))
            .Select(kind => Loc.GetString($"nanoparty-part-{kind.ToString().ToLowerInvariant()}"));
        args.PushMarkup(Loc.GetString("nanoparty-bench-missing", ("parts", string.Join(", ", missing))));
    }
}
