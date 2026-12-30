using System.Linq;
using System.Numerics;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Events;
using Content.Shared.Stunnable;
using Content.Shared.Timing.Systems;
using Robust.Shared.Audio;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._BW.NanoParty.Tests;

[RegisterComponent]
public sealed partial class NanoPartyMinefieldComponent : Component
{
    [DataField]
    public EntProtoId Sonar = "BWNanoPartySonar";

    [DataField]
    public EntProtoId Blip = "BWNanoPartyMineBlip";

    [DataField]
    public EntProtoId Blast = "BWNanoPartyBlast";

    [DataField]
    public EntProtoId Harvester = "BWNanoPartyHarvester";

    [DataField]
    public float MineDistance = 1.7f;

    [DataField]
    public float Trigger = 0.5f;

    [DataField]
    public float SonarRange = 3.6f;

    [DataField]
    public int Lives = 2;

    [DataField]
    public DamageSpecifier Damage = new();

    [DataField]
    public TimeSpan StunTime = TimeSpan.FromSeconds(1.6);

    [DataField]
    public TimeSpan HarvesterDelay = TimeSpan.FromSeconds(9);

    [DataField]
    public float HarvesterSpeed = 0.6f;

    [DataField]
    public float HarvesterGrowth = 0.012f;

    [DataField]
    public SoundSpecifier PingSound = new SoundPathSpecifier("/Audio/Machines/sonar-ping.ogg");

    [DataField]
    public SoundSpecifier BlastSound = new SoundPathSpecifier("/Audio/Effects/explosion_small2.ogg");

    [DataField]
    public SoundSpecifier HarvesterSound = new SoundPathSpecifier("/Audio/Machines/reclaimer_startup.ogg");

    [ViewVariables]
    public readonly List<Vector2> Mines = [];

    [ViewVariables]
    public readonly Dictionary<EntityUid, int> Hits = [];

    [ViewVariables]
    public readonly List<EntityUid> Blades = [];

    [ViewVariables]
    public TimeSpan HarvesterStart;

    [ViewVariables]
    public bool HarvesterMoves;
}

[RegisterComponent]
public sealed partial class NanoPartySonarComponent : Component;

public sealed partial class NanoPartyMinefieldSystem : NanoPartyRuleSystem<NanoPartyMinefieldComponent>
{
    private const int Attempts = 900;
    private const float View = 8.5f;

    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private UseDelaySystem _delay = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NanoPartySonarComponent, UseInHandEvent>(OnSonar);
    }

    protected override void Built(Entity<NanoPartyMinefieldComponent, NanoPartyArenaComponent> ent, IReadOnlyList<EntityUid> contestants)
    {
        var (_, rule, arena) = ent;
        var field = arena.GetMarks('m');
        for (var i = 0; i < Attempts; i++)
        {
            var tile = Random.Pick(field);
            var place = new Vector2(tile.X + Random.NextFloat(), tile.Y + Random.NextFloat());
            if (rule.Mines.All(mine => (mine - place).Length() >= rule.MineDistance))
                rule.Mines.Add(place);
        }

        foreach (var tile in arena.GetMarks('H'))
        {
            rule.Blades.Add(SpawnAtPosition(rule.Harvester, arena.At(tile)));
        }

        foreach (var body in contestants)
        {
            var sonar = SpawnAtPosition(rule.Sonar, Transform(body).Coordinates);
            _hands.TryPickupAnyHand(body, sonar, checkActionBlocker: false);
        }

        arena.CameraX = View;
        Xform.SetWorldPosition(arena.Camera, new Vector2(View, arena.Size.Y / 2f));
    }

    protected override void Started(Entity<NanoPartyMinefieldComponent, NanoPartyArenaComponent> ent)
    {
        ent.Comp1.HarvesterStart = Timing.CurTime + ent.Comp1.HarvesterDelay;
    }

    protected override void Ended(Entity<NanoPartyMinefieldComponent, NanoPartyArenaComponent> ent)
    {
        foreach (var blade in ent.Comp1.Blades)
        {
            _physics.SetLinearVelocity(blade, Vector2.Zero);
        }
    }

    protected override void Tick(Entity<NanoPartyMinefieldComponent, NanoPartyArenaComponent> ent, float frameTime)
    {
        var (_, rule, arena) = ent;
        var finish = arena.GetMarks('F').Min(tile => tile.X);
        var front = Drive(rule);
        foreach (var body in Party.GetPlaying().ToArray())
        {
            var position = Where(body);
            if (position.X >= finish)
            {
                Party.Finish(body);
                continue;
            }

            if (position.X <= front)
            {
                Party.Eliminate(body, "NanoPartyHostHarvester", true);
                continue;
            }

            Step(rule, arena, body, position);
        }

        var playing = Party.GetPlaying().ToList();
        if (playing.Count == 0)
            return;

        var leader = playing.Max(body => Where(body).X);
        var last = playing.Min(body => Where(body).X);
        arena.CameraX = Math.Clamp(Math.Max((leader + last) / 2, leader - View + 2), View, Math.Max(View, arena.Size.X - View));
        Party.SetSignal(Loc.GetString("nanoparty-signal-minefield", ("distance", Math.Max(0, (int) Math.Ceiling(finish - leader)))));
    }

    private float Drive(NanoPartyMinefieldComponent rule)
    {
        if (rule.Blades.Count == 0)
            return float.MinValue;

        var front = Where(rule.Blades[0]).X + 0.55f;
        var time = Timing.CurTime - rule.HarvesterStart;
        if (time < TimeSpan.Zero)
            return float.MinValue;

        if (!rule.HarvesterMoves)
        {
            rule.HarvesterMoves = true;
            Party.Say("NanoPartyHostHarvesterStart");
            foreach (var blade in rule.Blades)
            {
                Audio.PlayPvs(rule.HarvesterSound, blade, AudioParams.Default.WithVolume(-6));
            }
        }

        var speed = rule.HarvesterSpeed + rule.HarvesterGrowth * (float) time.TotalSeconds;
        foreach (var blade in rule.Blades)
        {
            _physics.SetLinearVelocity(blade, new Vector2(speed, 0));
        }

        rule.Mines.RemoveAll(mine => mine.X < front);
        return front;
    }

    private void Step(NanoPartyMinefieldComponent rule, NanoPartyArenaComponent arena, EntityUid body, Vector2 position)
    {
        var index = rule.Mines.FindIndex(mine => (mine - position).Length() <= rule.Trigger);
        if (index < 0)
            return;

        var place = arena.At(rule.Mines[index]);
        rule.Mines.RemoveAt(index);
        SpawnAtPosition(rule.Blast, place);
        Audio.PlayPvs(rule.BlastSound, place);

        var hits = rule.Hits.GetValueOrDefault(body) + 1;
        rule.Hits[body] = hits;
        if (hits >= rule.Lives)
        {
            Party.Eliminate(body, "NanoPartyHostMine", true);
            return;
        }

        _damageable.TryChangeDamage(body, rule.Damage, ignoreResistances: true);
        _stun.TryUpdateParalyzeDuration(body, rule.StunTime);
        Party.Say("NanoPartyHostMineHit", ("name", Party.GetContestant(body)?.Name ?? Name(body)));
    }

    private void OnSonar(Entity<NanoPartySonarComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled
            || Party.Arena is not { } running
            || !TryComp<NanoPartyMinefieldComponent>(running, out var rule)
            || Transform(args.User).MapUid != running.Comp2.Map
            || !_delay.TryResetDelay(ent.Owner, true))
        {
            return;
        }

        args.Handled = true;
        Audio.PlayPvs(rule.PingSound, args.User);
        var position = Where(args.User);
        foreach (var mine in rule.Mines)
        {
            if ((mine - position).Length() <= rule.SonarRange)
                SpawnAtPosition(rule.Blip, running.Comp2.At(mine));
        }
    }
}
