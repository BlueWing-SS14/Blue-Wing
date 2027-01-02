#nullable enable
using System.Linq;
using System.Numerics;
using Content.Server._BW.NanoParty.Tests;
using Content.Shared._BW.NanoParty;
using Content.Shared.Body;
using Content.Shared.Body.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Physics.Components;
using Robust.Shared.Player;

namespace Content.IntegrationTests.Tests._BW.NanoParty;

public sealed class NanoPartyRulesTest : NanoPartyTestBase
{
    private T Rule<T>() where T : IComponent
    {
        return SComp<T>(Party.Arena!.Value);
    }

    private void Next<T>(System.Action<T> change) where T : IComponent
    {
        change(Rule<T>());
    }

    private bool IsOut(ICommonSession session)
    {
        return Get(session).Status == NanoPartyContestantStatus.Out;
    }

    [Test]
    public async Task SawsKillAndStayInside()
    {
        var players = await CreatePlayers(3);
        await Play(players.Select(player => player.Session), "BWNanoPartyTestSaws");
        await Server.WaitPost(() =>
        {
            Put(Body(players[0].Session), new Vector2(1.5f, 1.5f));
            Put(Body(players[1].Session), new Vector2(1.5f, 13.5f));
            Put(Body(players[2].Session), new Vector2(19.5f, 1.5f));
            Rule<NanoPartySawsComponent>().Interval = TimeSpan.FromSeconds(0.5);
            Rule<NanoPartySawsComponent>().NextSaw = SGameTiming.CurTime;
            Rule<NanoPartySawsComponent>().Radius = 0;
        });

        var moved = 0f;
        for (var i = 0; i < 20; i++)
        {
            var before = Rule<NanoPartySawsComponent>().Saws.Select(saw => Xform.GetWorldPosition(saw.Uid)).ToList();
            await RunSeconds(1);
            for (var j = 0; j < before.Count; j++)
            {
                moved = Math.Max(moved, (Xform.GetWorldPosition(Rule<NanoPartySawsComponent>().Saws[j].Uid) - before[j]).Length());
            }

            await Server.WaitAssertion(() =>
            {
                foreach (var saw in Rule<NanoPartySawsComponent>().Saws)
                {
                    var place = Xform.GetWorldPosition(saw.Uid);
                    Assert.That(new Box2(Vector2.One, (Vector2) Arena.Size - Vector2.One).Contains(place), $"A saw escaped to {place}");
                    Assert.That(Arena.Solid.Contains(place.Floored()), Is.False, $"A saw is stuck in a wall at {place}");
                }
            });
        }

        Assert.That(moved, Is.GreaterThan(1.5f), "The saws do not move");
        Assert.That(Rule<NanoPartySawsComponent>().Saws, Has.Count.EqualTo(Rule<NanoPartySawsComponent>().MaxSaws));
        await Server.WaitPost(() =>
        {
            Rule<NanoPartySawsComponent>().Radius = 0.62f;
            Put(Body(players[0].Session), Xform.GetWorldPosition(Rule<NanoPartySawsComponent>().Saws[0].Uid));
        });
        await RunTicksSync(3);
        Assert.That(IsOut(players[0].Session), "The saw went through a contestant");
    }

    [TestCase("BWNanoPartyTestSaws")]
    [TestCase("BWNanoPartyTestTunnel")]
    [TestCase("BWNanoPartyTestMinefield")]
    [TestCase("BWNanoPartyTestDevice")]
    public async Task HazardsStopWithTest(string test)
    {
        var players = await CreatePlayers(3);
        await Play(players.Select(player => player.Session), test);
        await Server.WaitPost(() =>
        {
            if (SEntMan.TryGetComponent(Party.Arena!.Value, out NanoPartySawsComponent? saws))
                saws.WarmUp = TimeSpan.Zero;
            else if (SEntMan.TryGetComponent(Party.Arena!.Value, out NanoPartyMinefieldComponent? field))
                field.HarvesterStart = SGameTiming.CurTime;
            else if (SEntMan.TryGetComponent(Party.Arena!.Value, out NanoPartyDeviceComponent? device))
                device.NextDevice = SGameTiming.CurTime;
        });

        // Two phases of the tunnel pass before the train comes.
        for (var i = 0; i < 2; i++)
        {
            await Server.WaitPost(() =>
            {
                if (SEntMan.TryGetComponent(Party.Arena!.Value, out NanoPartyTunnelComponent? tunnel))
                    tunnel.NextPhase = SGameTiming.CurTime;
            });
            await RunTicksSync(2);
        }

        for (var i = 0; i < 120 && GetMoving() == 0; i++)
        {
            await RunTicksSync(1);
        }

        Assert.That(GetMoving(), Is.GreaterThan(0), "Nothing moved during the test");
        await Skip(NanoPartyStage.Results);
        Assert.That(GetMoving(), Is.Zero, "A hazard moves after the end");
    }

    private int GetMoving()
    {
        var count = 0;
        var query = SEntMan.EntityQueryEnumerator<PhysicsComponent, TransformComponent, MetaDataComponent>();
        while (query.MoveNext(out _, out var physics, out var xform, out var meta))
        {
            if (xform.MapID == Arena.MapId
                && meta.EntityPrototype?.ID is "BWNanoPartySaw" or "BWNanoPartyLocomotive" or "BWNanoPartyHarvester" or "BWNanoPartyDevice"
                && physics.LinearVelocity != Vector2.Zero)
            {
                count++;
            }
        }

        return count;
    }

    [Test]
    public async Task WrongPlatesFall()
    {
        var players = await CreatePlayers(3);
        await Play(players.Select(player => player.Session), "BWNanoPartyTestPlates");
        Assert.That(Rule<NanoPartyPlatesComponent>().Plates, Has.Count.EqualTo(40));
        Assert.That(Rule<NanoPartyPlatesComponent>().Signs, Is.Not.Empty);

        for (var i = 0; i < 4; i++)
        {
            await Server.WaitPost(() => Next<NanoPartyPlatesComponent>(rule => rule.NextPhase = SGameTiming.CurTime));
            await RunTicksSync(2);
        }

        Assert.That(Rule<NanoPartyPlatesComponent>().Phase, Is.EqualTo(NanoPartyPlatesPhase.Choice));
        await Server.WaitPost(() =>
        {
            var rule = Rule<NanoPartyPlatesComponent>();
            var safe = rule.Plates.Values.First(plate => plate.State == rule.Safe);
            var wrong = rule.Plates.Values.First(plate => plate.State != rule.Safe);
            Put(Body(players[0].Session), Xform.GetWorldPosition(safe.Uid));
            Put(Body(players[1].Session), Xform.GetWorldPosition(safe.Uid));
            Put(Body(players[2].Session), Xform.GetWorldPosition(wrong.Uid));
            rule.NextPhase = SGameTiming.CurTime;
        });
        await RunTicksSync(3);
        Assert.Multiple(() =>
        {
            Assert.That(IsOut(players[0].Session), Is.False);
            Assert.That(IsOut(players[1].Session), Is.False);
            Assert.That(IsOut(players[2].Session));
            Assert.That(Show.Stage, Is.EqualTo(NanoPartyStage.Playing));
        });

        await Server.WaitPost(() => Next<NanoPartyPlatesComponent>(rule => rule.NextPhase = SGameTiming.CurTime));
        await RunTicksSync(2);
        var plates = Rule<NanoPartyPlatesComponent>().Plates.Values;
        Assert.That(plates.Count(plate => plate.Lost), Is.EqualTo(Rule<NanoPartyPlatesComponent>().LostPlates));
        Assert.That(plates.Where(plate => !plate.Lost).All(plate => plate.State == NanoPartyPlateState.Blank));
    }

    [Test]
    public async Task NichesSaveOneEach()
    {
        var players = await CreatePlayers(4);
        await Play(players.Select(player => player.Session), "BWNanoPartyTestTunnel");
        await Server.WaitPost(() => Next<NanoPartyTunnelComponent>(rule => rule.NextPhase = SGameTiming.CurTime));
        await RunTicksSync(2);
        var open = Rule<NanoPartyTunnelComponent>().Nooks.Where(nook => nook.Open).ToList();
        Assert.That(open, Has.Count.EqualTo(3));

        await Server.WaitPost(() =>
        {
            Put(Body(players[0].Session), Center(open[0].Place));
            Put(Body(players[1].Session), Center(open[0].Door));
            Put(Body(players[2].Session), Center(open[1].Place));
        });
        await RunTicksSync(5);
        Assert.Multiple(() =>
        {
            Assert.That(open[0].Guest, Is.EqualTo(Body(players[0].Session)));
            Assert.That(open[0].Open, Is.False);
            Assert.That(open[2].Open);
            Assert.That(Xform.GetWorldPosition(Body(players[1].Session)).Floored(), Is.Not.EqualTo(open[0].Door), "Two people fit in a niche");
        });

        await Server.WaitPost(() => Next<NanoPartyTunnelComponent>(rule => rule.NextPhase = SGameTiming.CurTime));
        for (var i = 0; i < 12 && Rule<NanoPartyTunnelComponent>().Phase != NanoPartyTunnelPhase.Leave; i++)
        {
            await RunSeconds(0.5f);
        }

        Assert.Multiple(() =>
        {
            Assert.That(Rule<NanoPartyTunnelComponent>().Phase, Is.EqualTo(NanoPartyTunnelPhase.Leave), "The train is stuck");
            Assert.That(IsOut(players[0].Session), Is.False, "A niche did not save its guest");
            Assert.That(IsOut(players[1].Session), "The train missed a contestant");
            Assert.That(IsOut(players[2].Session), Is.False, "A niche did not save its guest");
            Assert.That(IsOut(players[3].Session), "The train missed a contestant");
        });

        await Server.WaitPost(() => Next<NanoPartyTunnelComponent>(rule => rule.NextPhase = SGameTiming.CurTime));
        await RunTicksSync(3);
        Assert.That(Arena.Marks['N'], Has.No.Member(Xform.GetWorldPosition(Body(players[0].Session)).Floored()), "A contestant stays in the niche");
        Assert.That(Rule<NanoPartyTunnelComponent>().Nooks.All(nook => nook.Shutter != null && !SDeleted(nook.Shutter.Value)));
    }

    [Test]
    public async Task DeviceIsPassedAndExplodes()
    {
        var players = await CreatePlayers(3);
        await Play(players.Select(player => player.Session), "BWNanoPartyTestDevice");
        await Server.WaitPost(() =>
        {
            Put(Body(players[0].Session), new Vector2(2.5f, 7.5f));
            Put(Body(players[1].Session), new Vector2(2.5f, 7.5f));
            Put(Body(players[2].Session), new Vector2(16.5f, 7.5f));
            Next<NanoPartyDeviceComponent>(rule => rule.NextDevice = SGameTiming.CurTime);
        });
        await RunTicksSync(3);
        Assert.That(Rule<NanoPartyDeviceComponent>().Active, Is.Not.Null);
        await Server.WaitPost(() => Next<NanoPartyDeviceComponent>(rule => rule.Target = Body(players[0].Session)));
        for (var i = 0; i < 10 && Rule<NanoPartyDeviceComponent>().Carrier == null; i++)
        {
            await RunSeconds(0.5f);
        }

        Assert.That(Rule<NanoPartyDeviceComponent>().Carrier, Is.EqualTo(Body(players[0].Session)), "The device did not catch the target");
        await Server.WaitPost(() => Next<NanoPartyDeviceComponent>(rule => rule.CanPassAt = SGameTiming.CurTime));
        await RunTicksSync(2);
        Assert.That(Rule<NanoPartyDeviceComponent>().Carrier, Is.EqualTo(Body(players[1].Session)), "The device was not passed on");
        var attachment = SComp<TransformComponent>(Rule<NanoPartyDeviceComponent>().Active!.Value);
        Assert.That(attachment.ParentUid, Is.EqualTo(Body(players[1].Session)));
        Assert.That(attachment.LocalPosition, Is.EqualTo(Vector2.Zero), "The headgear must stay centered when the carrier turns");

        await Server.WaitPost(() => Next<NanoPartyDeviceComponent>(rule => rule.BlowsAt = SGameTiming.CurTime));
        await RunTicksSync(3);
        Assert.Multiple(() =>
        {
            Assert.That(IsOut(players[0].Session), Is.False);
            Assert.That(IsOut(players[1].Session));
            Assert.That(IsOut(players[2].Session), Is.False);
            Assert.That(Rule<NanoPartyDeviceComponent>().Active, Is.Null);
        });
    }

    [Test]
    public async Task MinefieldIsARace()
    {
        var players = await CreatePlayers(4);
        await Play(players.Select(player => player.Session), "BWNanoPartyTestMinefield");
        var mines = Rule<NanoPartyMinefieldComponent>().Mines;
        Assert.That(mines, Has.Count.GreaterThan(40));

        var runner = players[0].Session;
        await Server.WaitPost(() =>
        {
            var body = Body(runner);
            var sonar = Server.System<SharedHandsSystem>().EnumerateHeld(body).Single(held => SHasComp<NanoPartySonarComponent>(held));
            Put(body, mines[^1] + new Vector2(1.2f, 0));
            Assert.That(Server.System<SharedInteractionSystem>().UseInHandInteraction(body, sonar));
        });
        Assert.That(SEntMan.EntityQuery<MetaDataComponent>().Any(meta => meta.EntityPrototype?.ID == "BWNanoPartyMineBlip"), "The sonar shows nothing");

        await Server.WaitPost(() => Put(Body(runner), mines[0]));
        await RunTicksSync(3);
        Assert.That(IsOut(runner), Is.False, "The first mine killed at once");
        await Server.WaitPost(() => Put(Body(runner), mines[0]));
        await RunTicksSync(3);
        Assert.That(IsOut(runner), "The second mine did not kill");

        var finish = Center(Arena.GetMarks('F')[0]);
        await Server.WaitPost(() => Put(Body(players[1].Session), finish));
        await RunTicksSync(3);
        Assert.That(Get(players[1].Session).Status, Is.EqualTo(NanoPartyContestantStatus.Finished));

        await Server.WaitPost(() => Put(Body(players[2].Session), finish));
        await RunTicksSync(3);
        await Server.WaitPost(() => Next<NanoPartyMinefieldComponent>(rule =>
        {
            rule.HarvesterStart = SGameTiming.CurTime;
            rule.HarvesterSpeed = 6;
        }));
        await RunSeconds(1.5f);
        Assert.That(IsOut(players[3].Session), "The harvester missed a contestant");

        await Skip(NanoPartyStage.Results);
        Assert.Multiple(() =>
        {
            Assert.That(Get(players[1].Session).Score, Is.EqualTo(4));
            Assert.That(Get(players[2].Session).Score, Is.EqualTo(3));
            Assert.That(Get(players[3].Session).Score, Is.EqualTo(1));
            Assert.That(Get(runner).Score, Is.Zero);
        });
    }

    [TestCase("MobHuman")]
    [TestCase("MobVox")]
    [TestCase("MobPlasmaman")]
    public async Task ArenaItselfIsHarmless(string species)
    {
        var players = await CreatePlayers(2, species);
        await Play(players.Select(player => player.Session), "BWNanoPartyTestFactory");
        await RunSeconds(15);
        await Server.WaitAssertion(() =>
        {
            foreach (var (session, _) in players)
            {
                Assert.That(IsOut(session), Is.False);
                Assert.That(Server.System<DamageableSystem>().GetTotalDamage(Body(session)), Is.EqualTo(FixedPoint2.Zero), "The arena hurts by itself");
            }

            var bodies = players.Select(player => Body(player.Session)).ToList();
            var brains = SEntMan.EntityQueryEnumerator<BrainComponent, OrganComponent>();
            while (brains.MoveNext(out _, out var brain, out var organ))
            {
                if (organ.Body is { } body && bodies.Contains(body))
                    Assert.That(brain.AirSaturation, Is.EqualTo(1f), "A contestant is suffocating");
            }
        });
    }

    [Test]
    public async Task PistolIsBuiltOnOwnBench()
    {
        var players = await CreatePlayers(2);
        await Play(players.Select(player => player.Session), "BWNanoPartyTestFactory");
        await Server.WaitAssertion(() =>
        {
            var body = Body(players[0].Session);
            var benches = SEntMan.EntityQuery<NanoPartyBenchComponent>().ToList();
            Assert.That(benches, Has.Count.EqualTo(2));
            var own = benches.Single(bench => bench.Number == Get(players[0].Session).Number).Owner;
            var foreign = benches.Single(bench => bench.Number != Get(players[0].Session).Number).Owner;
            var interaction = Server.System<SharedInteractionSystem>();
            var hands = Server.System<SharedHandsSystem>();

            foreach (var part in new[] { "BWNanoPartyPartFrame", "BWNanoPartyPartBarrel", "BWNanoPartyPartBolt" })
            {
                var item = SSpawnAtPosition(part, SComp<TransformComponent>(body).Coordinates);
                Assert.That(hands.TryPickupAnyHand(body, item), $"{part}: held {hands.EnumerateHeld(body).Count()}, hands {hands.EnumerateHands(body).Count()}");
                Xform.SetCoordinates(body, SComp<TransformComponent>(foreign).Coordinates.Offset(new Vector2(0, 0.8f)));
                interaction.InteractUsing(body, item, foreign, SComp<TransformComponent>(foreign).Coordinates, checkCanInteract: false, checkCanUse: false);
                Assert.That(SComp<NanoPartyBenchComponent>(foreign).Parts, Is.Empty, "A stranger can use the bench");
                interaction.InteractUsing(body, item, own, SComp<TransformComponent>(own).Coordinates, checkCanInteract: false, checkCanUse: false);
            }

            var pistol = hands.EnumerateHeld(body).Single(held => SHasComp<GunComponent>(held));
            Assert.That(SComp<MetaDataComponent>(pistol).EntityPrototype?.ID, Is.EqualTo("BWNanoPartyPistol"));
            Assert.That(SComp<NanoPartyBenchComponent>(own).Parts, Is.Empty);
        });
    }
}
