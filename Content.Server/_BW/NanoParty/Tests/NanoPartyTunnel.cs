using System.Linq;
using System.Numerics;
using Content.Shared._BW.NanoParty;
using Robust.Shared.Audio;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._BW.NanoParty.Tests;

[RegisterComponent]
public sealed partial class NanoPartyTunnelComponent : Component
{
    [DataField]
    public EntProtoId Shutter = "BWNanoPartyShutter";

    [DataField]
    public EntProtoId Lamp = "BWNanoPartyLamp";

    [DataField]
    public EntProtoId Locomotive = "BWNanoPartyLocomotive";

    [DataField]
    public List<EntProtoId> Cars = ["BWNanoPartyCarOre", "BWNanoPartyCarTank"];

    [DataField]
    public int MaxCars = 3;

    [DataField]
    public float CarLength = 5f;

    [DataField]
    public float Speed = 15f;

    [DataField]
    public float WaitTime = 3.5f;

    [DataField]
    public float WarningTime = 5.5f;

    [DataField]
    public float MinWarningTime = 3.2f;

    [DataField]
    public float WarningStep = 0.4f;

    [DataField]
    public float LeaveTime = 3f;

    [DataField]
    public SoundSpecifier HornSound = new SoundPathSpecifier("/Audio/Effects/Vehicle/carhorn.ogg");

    [DataField]
    public SoundSpecifier WarningSound = new SoundPathSpecifier("/Audio/Machines/warning_buzzer.ogg");

    [DataField]
    public SoundSpecifier ShutterSound = new SoundPathSpecifier("/Audio/Machines/shutter.ogg");

    [DataField]
    public SoundSpecifier TrainSound = new SoundPathSpecifier("/Audio/Ambience/ambitrain1.ogg");

    [ViewVariables]
    public NanoPartyTunnelPhase Phase;

    [ViewVariables]
    public TimeSpan NextPhase;

    [ViewVariables]
    public int Cycle;

    [ViewVariables]
    public readonly List<NanoPartyNook> Nooks = [];

    [ViewVariables]
    public readonly List<EntityUid> Train = [];
}

public enum NanoPartyTunnelPhase : byte
{
    Wait,
    Warning,
    Train,
    Leave,
}

public sealed class NanoPartyNook(Vector2i place, Vector2i door, EntityUid lamp)
{
    public readonly Vector2i Place = place;
    public readonly Vector2i Door = door;
    public readonly EntityUid Lamp = lamp;
    public EntityUid? Shutter;
    public EntityUid? Guest;
    public bool Open;
}

public sealed partial class NanoPartyTunnelSystem : NanoPartyRuleSystem<NanoPartyTunnelComponent>
{
    private const float HalfTrack = 1.5f;

    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;

    protected override void Built(Entity<NanoPartyTunnelComponent, NanoPartyArenaComponent> ent, IReadOnlyList<EntityUid> contestants)
    {
        var (_, rule, arena) = ent;
        var doors = arena.GetMarks('D').ToHashSet();
        foreach (var place in arena.GetMarks('N'))
        {
            var door = doors.Contains(place + Vector2i.Down) ? place + Vector2i.Down : place + Vector2i.Up;
            var nook = new NanoPartyNook(place, door, SpawnAtPosition(rule.Lamp, arena.At(place)));
            rule.Nooks.Add(nook);
            Close(rule, arena, nook, NanoPartyLampState.Off);
        }
    }

    protected override void Started(Entity<NanoPartyTunnelComponent, NanoPartyArenaComponent> ent)
    {
        Switch(ent.Comp1, NanoPartyTunnelPhase.Wait, ent.Comp1.WaitTime);
    }

    protected override void Ended(Entity<NanoPartyTunnelComponent, NanoPartyArenaComponent> ent)
    {
        foreach (var car in ent.Comp1.Train)
        {
            _physics.SetLinearVelocity(car, Vector2.Zero);
        }
    }

    protected override void Tick(Entity<NanoPartyTunnelComponent, NanoPartyArenaComponent> ent, float frameTime)
    {
        var (_, rule, arena) = ent;
        if (rule.Phase is NanoPartyTunnelPhase.Warning or NanoPartyTunnelPhase.Train)
            Shelter(rule, arena);

        if (rule.Phase == NanoPartyTunnelPhase.Train && Ride(rule, arena))
            Leave(rule, arena);

        if (Timing.CurTime < rule.NextPhase)
            return;

        switch (rule.Phase)
        {
            case NanoPartyTunnelPhase.Wait:
                Warn(rule, arena);
                break;
            case NanoPartyTunnelPhase.Warning:
                Send(rule, arena);
                break;
            case NanoPartyTunnelPhase.Leave:
                PushOut(rule, arena);
                Switch(rule, NanoPartyTunnelPhase.Wait, rule.WaitTime);
                break;
        }
    }

    private void Switch(NanoPartyTunnelComponent rule, NanoPartyTunnelPhase phase, float seconds)
    {
        rule.Phase = phase;
        rule.NextPhase = Timing.CurTime + TimeSpan.FromSeconds(seconds);
    }

    private void Close(NanoPartyTunnelComponent rule, NanoPartyArenaComponent arena, NanoPartyNook nook, NanoPartyLampState lamp)
    {
        nook.Open = false;
        nook.Shutter ??= SpawnAtPosition(rule.Shutter, arena.At(nook.Door));
        _appearance.SetData(nook.Lamp, NanoPartyVisuals.Lamp, lamp);
    }

    private void Open(NanoPartyNook nook, NanoPartyLampState lamp)
    {
        nook.Open = true;
        if (nook.Shutter is { } shutter)
            Del(shutter);

        nook.Shutter = null;
        _appearance.SetData(nook.Lamp, NanoPartyVisuals.Lamp, lamp);
    }

    private void Warn(NanoPartyTunnelComponent rule, NanoPartyArenaComponent arena)
    {
        var free = Math.Clamp(Party.CountPlaying() - 1, 1, rule.Nooks.Count);
        var order = rule.Nooks.ToList();
        Random.Shuffle(order);
        foreach (var nook in order.Take(free))
        {
            nook.Guest = null;
            Open(nook, NanoPartyLampState.Free);
        }

        Party.PlayEverywhere(rule.WarningSound);
        Party.PlayEverywhere(rule.ShutterSound);
        Party.SetSignal(Loc.GetString("nanoparty-signal-nooks", ("count", free)));
        Switch(rule, NanoPartyTunnelPhase.Warning, Math.Max(rule.MinWarningTime, rule.WarningTime - rule.Cycle * rule.WarningStep));
    }

    private void Shelter(NanoPartyTunnelComponent rule, NanoPartyArenaComponent arena)
    {
        foreach (var nook in rule.Nooks)
        {
            if (!nook.Open || nook.Guest != null)
                continue;

            var center = new Vector2(nook.Place.X + 0.5f, nook.Place.Y + 0.5f);
            var guest = Party.GetPlaying()
                .Where(body => (Where(body) - center).Length() <= 0.42f)
                .Cast<EntityUid?>()
                .FirstOrDefault();
            if (guest == null)
                continue;

            nook.Guest = guest;
            Clear(arena, nook, guest);
            Close(rule, arena, nook, NanoPartyLampState.Taken);
            Audio.PlayPvs(rule.ShutterSound, nook.Lamp);
            if (rule.Phase == NanoPartyTunnelPhase.Warning)
                Party.SetSignal(Loc.GetString("nanoparty-signal-nooks", ("count", rule.Nooks.Count(other => other.Open))));
        }
    }

    private void Send(NanoPartyTunnelComponent rule, NanoPartyArenaComponent arena)
    {
        var track = arena.GetMarks('=');
        var middle = (track.Min(tile => tile.Y) + track.Max(tile => tile.Y) + 1) / 2f;
        var start = -rule.CarLength / 2;
        var count = Random.Next(1, rule.MaxCars + 1);
        for (var i = 0; i <= count; i++)
        {
            var prototype = i == 0 ? rule.Locomotive : Random.Pick(rule.Cars);
            var car = SpawnAtPosition(prototype, arena.At(new Vector2(start - i * rule.CarLength, middle)));
            _physics.SetLinearVelocity(car, new Vector2(rule.Speed, 0));
            rule.Train.Add(car);
        }

        Party.PlayEverywhere(rule.HornSound);
        Audio.PlayPvs(rule.TrainSound, rule.Train[0], AudioParams.Default.WithVolume(4));
        Party.SetSignal(Loc.GetString("nanoparty-signal-train"));
        rule.Phase = NanoPartyTunnelPhase.Train;
        rule.NextPhase = TimeSpan.MaxValue;
    }

    private bool Ride(NanoPartyTunnelComponent rule, NanoPartyArenaComponent arena)
    {
        var passed = true;
        var guests = rule.Nooks.Where(nook => nook.Guest != null).Select(nook => nook.Guest!.Value).ToHashSet();
        foreach (var car in rule.Train)
        {
            _physics.SetLinearVelocity(car, new Vector2(rule.Speed, 0));
            var position = Where(car);
            passed &= position.X - rule.CarLength / 2 > arena.Size.X;
            foreach (var body in Party.GetPlaying().ToArray())
            {
                var way = Vector2.Abs(Where(body) - position);
                if (!guests.Contains(body) && way.X < rule.CarLength / 2 + 0.2f && way.Y < HalfTrack + 1)
                    Party.Eliminate(body, "NanoPartyHostTrain", true);
            }
        }

        return passed;
    }

    private void Leave(NanoPartyTunnelComponent rule, NanoPartyArenaComponent arena)
    {
        foreach (var car in rule.Train)
        {
            QueueDel(car);
        }

        rule.Train.Clear();
        rule.Cycle++;
        foreach (var nook in rule.Nooks)
        {
            if (nook.Guest != null || nook.Open)
                Open(nook, NanoPartyLampState.Off);
        }

        Party.PlayEverywhere(rule.ShutterSound);
        Party.SetSignal(Loc.GetString("nanoparty-signal-leave"));
        Switch(rule, NanoPartyTunnelPhase.Leave, rule.LeaveTime);
    }

    private void PushOut(NanoPartyTunnelComponent rule, NanoPartyArenaComponent arena)
    {
        foreach (var nook in rule.Nooks)
        {
            Clear(arena, nook, null);
            nook.Guest = null;
            Close(rule, arena, nook, NanoPartyLampState.Off);
        }

        Party.SetSignal(null);
    }

    private void Clear(NanoPartyArenaComponent arena, NanoPartyNook nook, EntityUid? guest)
    {
        var outside = nook.Door + (nook.Door - nook.Place);
        foreach (var body in Party.GetPlaying().ToArray())
        {
            var tile = Where(body).Floored();
            if (body != guest && (tile == nook.Place || tile == nook.Door))
                Xform.SetCoordinates(body, arena.At(outside));
        }
    }
}
