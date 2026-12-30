using System.Linq;
using System.Numerics;
using Content.Shared._BW.NanoParty;
using Robust.Shared.Audio;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._BW.NanoParty.Tests;

[RegisterComponent]
public sealed partial class NanoPartySawsComponent : Component
{
    [DataField]
    public EntProtoId Saw = "BWNanoPartySaw";

    [DataField]
    public int MaxSaws = 7;

    [DataField]
    public TimeSpan Interval = TimeSpan.FromSeconds(7);

    [DataField]
    public TimeSpan WarmUp = TimeSpan.FromSeconds(1.8);

    [DataField]
    public float Speed = 4.4f;

    [DataField]
    public float SpeedGrowth = 0.35f;

    [DataField]
    public float Radius = 0.62f;

    [DataField]
    public SoundSpecifier LaunchSound = new SoundPathSpecifier("/Audio/Weapons/chainsaw_rev.ogg");

    [DataField]
    public SoundSpecifier BounceSound = new SoundPathSpecifier("/Audio/Effects/metal_scrape1.ogg");

    [DataField]
    public SoundSpecifier KillSound = new SoundPathSpecifier("/Audio/Effects/saw.ogg");

    [ViewVariables]
    public TimeSpan NextSaw;

    [ViewVariables]
    public readonly List<NanoPartySaw> Saws = [];
}

public sealed class NanoPartySaw(EntityUid uid, Vector2 direction, float speed, TimeSpan startsAt)
{
    public readonly EntityUid Uid = uid;
    public readonly float Speed = speed;
    public readonly TimeSpan StartsAt = startsAt;
    public Vector2 Direction = direction;
    public bool Spinning;
    public TimeSpan NextTurn;
}

public sealed partial class NanoPartySawsSystem : NanoPartyRuleSystem<NanoPartySawsComponent>
{
    private static readonly TimeSpan TurnPause = TimeSpan.FromSeconds(0.4);

    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;

    protected override void Started(Entity<NanoPartySawsComponent, NanoPartyArenaComponent> ent)
    {
        ent.Comp1.NextSaw = Timing.CurTime;
    }

    protected override void Ended(Entity<NanoPartySawsComponent, NanoPartyArenaComponent> ent)
    {
        foreach (var saw in ent.Comp1.Saws)
        {
            _physics.SetLinearVelocity(saw.Uid, Vector2.Zero);
        }
    }

    protected override void Tick(Entity<NanoPartySawsComponent, NanoPartyArenaComponent> ent, float frameTime)
    {
        var (_, rule, arena) = ent;
        if (Timing.CurTime >= rule.NextSaw && rule.Saws.Count < rule.MaxSaws)
            Launch(rule, arena);

        foreach (var saw in rule.Saws)
        {
            if (Timing.CurTime < saw.StartsAt)
                continue;

            if (!saw.Spinning)
            {
                saw.Spinning = true;
                _appearance.SetData(saw.Uid, NanoPartyVisuals.Saw, true);
            }

            Bounce(rule, arena, saw, frameTime);
            _physics.SetLinearVelocity(saw.Uid, saw.Direction * saw.Speed);
            Cut(rule, saw);
        }

        Separate(rule);
    }

    private void Launch(NanoPartySawsComponent rule, NanoPartyArenaComponent arena)
    {
        rule.NextSaw = Timing.CurTime + rule.Interval;
        var hatches = arena.GetMarks('C');
        var uid = SpawnAtPosition(rule.Saw, arena.At(Random.Pick(hatches)));
        var speed = rule.Speed + rule.SpeedGrowth * rule.Saws.Count;
        rule.Saws.Add(new NanoPartySaw(uid, GetDiagonal(), speed, Timing.CurTime + rule.WarmUp));
        Audio.PlayPvs(rule.LaunchSound, uid);
        Party.SetSignal(Loc.GetString("nanoparty-signal-saws", ("count", rule.Saws.Count)));
    }

    private Vector2 GetDiagonal()
    {
        return new Vector2(Random.Prob(0.5f) ? 1 : -1, Random.Prob(0.5f) ? 1 : -1).Normalized();
    }

    private void Bounce(NanoPartySawsComponent rule, NanoPartyArenaComponent arena, NanoPartySaw saw, float frameTime)
    {
        var position = Where(saw.Uid);
        var step = saw.Speed * frameTime + 0.45f;
        var turned = false;
        if (IsSolid(arena, position + new Vector2(MathF.Sign(saw.Direction.X) * step, 0)))
        {
            saw.Direction.X = -saw.Direction.X;
            turned = true;
        }

        if (IsSolid(arena, position + new Vector2(0, MathF.Sign(saw.Direction.Y) * step)))
        {
            saw.Direction.Y = -saw.Direction.Y;
            turned = true;
        }

        if (!turned && IsSolid(arena, position + saw.Direction * step))
        {
            saw.Direction = -saw.Direction;
            turned = true;
        }

        if (!turned || Timing.CurTime < saw.NextTurn)
            return;

        saw.NextTurn = Timing.CurTime + TurnPause;
        Audio.PlayPvs(rule.BounceSound, saw.Uid, AudioParams.Default.WithVolume(-10).WithVariation(0.1f));
    }

    private static bool IsSolid(NanoPartyArenaComponent arena, Vector2 position)
    {
        return arena.Solid.Contains(position.Floored());
    }

    private void Cut(NanoPartySawsComponent rule, NanoPartySaw saw)
    {
        var position = Where(saw.Uid);
        foreach (var body in Party.GetPlaying().ToArray())
        {
            if ((Where(body) - position).Length() > rule.Radius)
                continue;

            Audio.PlayPvs(rule.KillSound, saw.Uid);
            Party.Eliminate(body, "NanoPartyHostSaw", true);
        }
    }

    private void Separate(NanoPartySawsComponent rule)
    {
        for (var i = 0; i < rule.Saws.Count; i++)
        {
            for (var j = i + 1; j < rule.Saws.Count; j++)
            {
                var (first, second) = (rule.Saws[i], rule.Saws[j]);
                if (!first.Spinning || !second.Spinning)
                    continue;

                var way = Where(second.Uid) - Where(first.Uid);
                if (way.Length() > 0.9f || Vector2.Dot(second.Direction - first.Direction, way) >= 0)
                    continue;

                (first.Direction, second.Direction) = (second.Direction, first.Direction);
            }
        }
    }
}
