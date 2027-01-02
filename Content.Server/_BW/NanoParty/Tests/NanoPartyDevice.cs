using System.Linq;
using System.Numerics;
using Content.Shared._BW.NanoParty;
using Content.Shared.Sprite;
using Robust.Shared.Audio;
using Robust.Shared.Map;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._BW.NanoParty.Tests;

[RegisterComponent]
public sealed partial class NanoPartyDeviceComponent : Component
{
    [DataField]
    public EntProtoId Device = "BWNanoPartyDevice";

    [DataField]
    public EntProtoId Blast = "BWNanoPartyBlast";

    [DataField]
    public float FuseTime = 14f;

    [DataField]
    public float MinFuseTime = 7f;

    [DataField]
    public float FuseStep = 1.5f;

    [DataField]
    public float Speed = 3.4f;

    [DataField]
    public float SpeedGrowth = 0.5f;

    [DataField]
    public float Reach = 0.75f;

    [DataField]
    public TimeSpan PassPause = TimeSpan.FromSeconds(1.2);

    [DataField]
    public TimeSpan RestTime = TimeSpan.FromSeconds(3);

    [DataField]
    public SoundSpecifier BeepSound = new SoundPathSpecifier("/Audio/Effects/beep_landmine.ogg");

    [DataField]
    public SoundSpecifier CatchSound = new SoundPathSpecifier("/Audio/Effects/snap.ogg");

    [DataField]
    public SoundSpecifier BlastSound = new SoundPathSpecifier("/Audio/Effects/explosion_small1.ogg");

    [ViewVariables]
    public EntityUid? Active;

    [ViewVariables]
    public EntityUid? Target;

    [ViewVariables]
    public EntityUid? Carrier;

    [ViewVariables]
    public TimeSpan BlowsAt;

    [ViewVariables]
    public TimeSpan CanPassAt;

    [ViewVariables]
    public TimeSpan NextDevice;

    [ViewVariables]
    public TimeSpan NextBeep;

    [ViewVariables]
    public int Cycle;
}

public sealed partial class NanoPartyDeviceSystem : NanoPartyRuleSystem<NanoPartyDeviceComponent>
{
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedScaleVisualsSystem _scale = default!;

    protected override void Started(Entity<NanoPartyDeviceComponent, NanoPartyArenaComponent> ent)
    {
        ent.Comp1.NextDevice = Timing.CurTime + TimeSpan.FromSeconds(1.5);
    }

    protected override void Ended(Entity<NanoPartyDeviceComponent, NanoPartyArenaComponent> ent)
    {
        if (ent.Comp1.Active is { } device && Exists(device))
            _physics.SetLinearVelocity(device, Vector2.Zero);
    }

    protected override void Tick(Entity<NanoPartyDeviceComponent, NanoPartyArenaComponent> ent, float frameTime)
    {
        var (_, rule, arena) = ent;
        if (rule.Active is not { } device || !Exists(device))
        {
            if (Timing.CurTime >= rule.NextDevice)
                Launch(rule, arena);
            return;
        }

        if (rule.Carrier is { } carrier)
            Carry(rule, arena, device, carrier);
        else
            Hunt(rule, device);
    }

    protected override void Out(Entity<NanoPartyDeviceComponent, NanoPartyArenaComponent> ent, EntityUid body)
    {
        var rule = ent.Comp1;
        if (rule.Target == body)
            rule.Target = null;

        if (rule.Carrier != body || rule.Active is not { } device)
            return;

        rule.Carrier = null;
        Unseat(ent.Comp2, device);
    }

    private void Launch(NanoPartyDeviceComponent rule, NanoPartyArenaComponent arena)
    {
        rule.Active = SpawnAtPosition(rule.Device, arena.At(Random.Pick(arena.GetMarks('C'))));
        rule.Carrier = null;
        rule.Target = null;
    }

    private void Hunt(NanoPartyDeviceComponent rule, EntityUid device)
    {
        var playing = Party.GetPlaying().ToList();
        if (playing.Count == 0)
        {
            _physics.SetLinearVelocity(device, Vector2.Zero);
            return;
        }

        if (rule.Target is not { } target || !playing.Contains(target))
        {
            target = Random.Pick(playing);
            rule.Target = target;
            var name = Party.GetContestant(target)?.Name ?? Name(target);
            Party.Say("NanoPartyHostDeviceTarget", ("name", name));
            Party.SetSignal(Loc.GetString("nanoparty-signal-device-target", ("name", name)));
        }

        var way = Where(target) - Where(device);
        if (way.Length() <= rule.Reach)
        {
            var fuse = Math.Max(rule.MinFuseTime, rule.FuseTime - rule.Cycle * rule.FuseStep);
            rule.BlowsAt = Timing.CurTime + TimeSpan.FromSeconds(fuse);
            Attach(rule, device, target);
            return;
        }

        _physics.SetLinearVelocity(device, way.Normalized() * (rule.Speed + rule.Cycle * rule.SpeedGrowth));
    }

    private void Carry(NanoPartyDeviceComponent rule, NanoPartyArenaComponent arena, EntityUid device, EntityUid carrier)
    {
        var left = rule.BlowsAt - Timing.CurTime;
        if (left <= TimeSpan.Zero)
        {
            Blow(rule, arena, device, carrier);
            return;
        }

        if (Timing.CurTime >= rule.NextBeep)
        {
            rule.NextBeep = Timing.CurTime + TimeSpan.FromSeconds(Math.Clamp(left.TotalSeconds / 8, 0.15, 1));
            Audio.PlayPvs(rule.BeepSound, carrier);
            Party.SetSignal(Loc.GetString("nanoparty-signal-device-carrier",
                ("name", Party.GetContestant(carrier)?.Name ?? Name(carrier)),
                ("seconds", (int) Math.Ceiling(left.TotalSeconds))));
        }

        if (Timing.CurTime < rule.CanPassAt)
            return;

        var position = Where(carrier);
        var next = Party.GetPlaying()
            .Where(body => body != carrier && (Where(body) - position).Length() <= rule.Reach)
            .Cast<EntityUid?>()
            .FirstOrDefault();
        if (next is not { } receiver)
            return;

        Party.Say("NanoPartyHostDevicePass", ("name", Party.GetContestant(receiver)?.Name ?? Name(receiver)));
        Attach(rule, device, receiver);
    }

    private void Attach(NanoPartyDeviceComponent rule, EntityUid device, EntityUid carrier)
    {
        rule.Carrier = carrier;
        rule.Target = null;
        rule.CanPassAt = Timing.CurTime + rule.PassPause;
        rule.NextBeep = Timing.CurTime;
        _physics.SetLinearVelocity(device, Vector2.Zero);
        // The armed sprite uses the same canvas as a worn hat. A local offset would orbit the wearer.
        Xform.SetCoordinates(device, new EntityCoordinates(carrier, Vector2.Zero));
        _scale.SetSpriteScale(device, _scale.GetSpriteScale(carrier));
        _appearance.SetData(device, NanoPartyVisuals.Device, true);
        Audio.PlayPvs(rule.CatchSound, carrier);
    }

    private void Unseat(NanoPartyArenaComponent arena, EntityUid device)
    {
        Xform.SetCoordinates(device, arena.At(Where(device)));
        _scale.SetSpriteScale(device, Vector2.One);
        _appearance.SetData(device, NanoPartyVisuals.Device, false);
    }

    private void Blow(NanoPartyDeviceComponent rule, NanoPartyArenaComponent arena, EntityUid device, EntityUid carrier)
    {
        var place = arena.At(Where(carrier));
        rule.Active = null;
        rule.Carrier = null;
        rule.Cycle++;
        rule.NextDevice = Timing.CurTime + rule.RestTime;
        Xform.SetCoordinates(device, place);
        QueueDel(device);

        SpawnAtPosition(rule.Blast, place);
        Audio.PlayPvs(rule.BlastSound, place);
        Party.SetSignal(null);
        Party.Eliminate(carrier, "NanoPartyHostDevice", true);
    }
}
