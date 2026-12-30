#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.Server._BW.NanoParty;
using Content.Server.GameTicking;
using Content.Server.Mech.Systems;
using Content.Server.Medical;
using Content.Server.Storage.EntitySystems;
using Content.Shared._BW.NanoParty;
using Content.Shared.Ghost.Components;
using Content.Shared.Ghost.Systems;
using Content.Shared.Interaction.Components;
using Content.Shared.Inventory;
using Content.Shared.Mech.Components;
using Content.Shared.Medical.Cryogenics;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Components;
using Content.Shared.Silicons.StationAi;
using Content.Shared.Storage.Components;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._BW.NanoParty;

public sealed class NanoPartyShowTest : NanoPartyTestBase
{
    private static readonly EntProtoId Saws = "BWNanoPartyTestSaws";
    private static readonly EntProtoId Plates = "BWNanoPartyTestPlates";

    [Test]
    public async Task WholeShow()
    {
        var players = await CreatePlayers(4);
        var sessions = players.Select(player => player.Session).ToList();
        var places = players.ToDictionary(player => player.Body, player => SComp<TransformComponent>(player.Body).Coordinates);
        var tests = Party.GetTests().Select(test => test.Id).ToArray();
        Assert.That(tests, Has.Length.EqualTo(6));

        await Start(sessions, tests, new NanoPartyConditions(true, false, false));
        foreach (var (session, body) in players)
        {
            Assert.That(session.AttachedEntity, Is.EqualTo(body), "Contestants were taken before the show began");
        }

        await Skip(NanoPartyStage.Briefing);
        for (var round = 0; round < tests.Length; round++)
        {
            Assert.Multiple(() =>
            {
                Assert.That(Show.Test, Is.EqualTo(tests[round]));
                Assert.That(Show.Round, Is.EqualTo(round + 1));
                Assert.That(SEntMan.EntityExists(SGetEntity(Show.Camera)));
                foreach (var (session, original) in players)
                {
                    var body = Body(session);
                    Assert.That(session.AttachedEntity, Is.EqualTo(body), "A contestant does not control the double");
                    Assert.That(body, Is.Not.EqualTo(original));
                    Assert.That(SName(body), Is.EqualTo(SName(original)));
                    Assert.That(SComp<TransformComponent>(body).GridUid, Is.EqualTo(Arena.Grid));
                    Assert.That(SHasComp<BlockMovementComponent>(body), "A contestant can walk during the briefing");
                    Assert.That(Server.System<InventorySystem>().TryGetSlotEntity(body, "jumpsuit", out _), "A contestant is naked");
                    Assert.That(SMetaData(original).EntityPaused, "The real body is not put away");
                }
            });

            await Skip(NanoPartyStage.Countdown);
            await Skip(NanoPartyStage.Playing);
            Assert.That(sessions.Any(session => SHasComp<BlockMovementComponent>(Body(session))), Is.False);
            await RunSeconds(1);
            Assert.That(Show.Stage, Is.EqualTo(NanoPartyStage.Playing), $"{tests[round]} ended by itself");

            await Server.WaitPost(() =>
            {
                foreach (var session in sessions.Skip(1))
                {
                    if (Get(session).Playing)
                        Party.Eliminate(Body(session), "NanoPartyHostDeath", true);
                }
            });
            await RunTicksSync(5);
            Assert.That(sessions.Skip(1).All(session => SHasComp<NanoPartySpectatorComponent>(session.AttachedEntity!.Value)));
            await Skip(NanoPartyStage.Results);
            await Skip(round + 1 < tests.Length ? NanoPartyStage.Briefing : NanoPartyStage.Finale);
        }

        Assert.That(Show.LastWinner, Is.EqualTo(Get(sessions[0]).Name));
        await Skip(NanoPartyStage.Off);
        await RunTicksSync(5);
        Assert.Multiple(() =>
        {
            Assert.That(Party.Contestants, Is.Empty);
            Assert.That(SEntMan.EntityQuery<NanoPartyContestantComponent>(true), Is.Empty, "Doubles are left behind");
            Assert.That(SEntMan.EntityQuery<NanoPartySpectatorComponent>(true), Is.Empty, "Spectators are left behind");
            Assert.That(SEntMan.EntityQuery<NanoPartyArenaComponent>(true), Is.Empty, "Arenas are left behind");
            foreach (var (session, body) in players)
            {
                Assert.That(session.AttachedEntity, Is.EqualTo(body), "A contestant did not get the body back");
                Assert.That(SMetaData(body).EntityPaused, Is.False);
                var place = SComp<TransformComponent>(body).Coordinates;
                Assert.That(place.EntityId, Is.EqualTo(places[body].EntityId));
                Assert.That((place.Position - places[body].Position).Length(), Is.LessThan(0.5f), "The body came back to another place");
            }
        });
    }

    [Test]
    public async Task LosersCanBeRemoved()
    {
        var players = await CreatePlayers(3);
        await Start(players.Select(player => player.Session), [Saws], new NanoPartyConditions(false, false, true));
        await Skip(NanoPartyStage.Briefing);
        await Skip(NanoPartyStage.Countdown);
        await Skip(NanoPartyStage.Playing);
        await Server.WaitPost(() =>
        {
            Party.Eliminate(Body(players[0].Session), "NanoPartyHostDeath");
            Party.Eliminate(Body(players[2].Session), "NanoPartyHostDeath");
        });
        await Skip(NanoPartyStage.Results);
        await Skip(NanoPartyStage.Finale);
        await Skip(NanoPartyStage.Off);
        await RunTicksSync(5);

        Assert.Multiple(() =>
        {
            Assert.That(players[1].Session.AttachedEntity, Is.EqualTo(players[1].Body), "The winner lost the body");
            foreach (var (session, body) in new[] { players[0], players[2] })
            {
                Assert.That(SDeleted(body), "A loser's body stayed in the round");
                Assert.That(SHasComp<GhostComponent>(session.AttachedEntity!.Value), "A loser is not a ghost");
            }
        });
    }

    [TestCase(NanoPartyStage.Opening)]
    [TestCase(NanoPartyStage.Briefing)]
    [TestCase(NanoPartyStage.Playing)]
    [TestCase(NanoPartyStage.Results)]
    public async Task StoppedShowReturnsEveryone(NanoPartyStage stage)
    {
        var players = await CreatePlayers(3);
        await Start(players.Select(player => player.Session), [Saws], new NanoPartyConditions(false, false, true));
        foreach (var next in new[] { NanoPartyStage.Briefing, NanoPartyStage.Countdown, NanoPartyStage.Playing, NanoPartyStage.Results })
        {
            if (Show.Stage == stage)
                break;

            await Skip(next);
        }

        if (stage == NanoPartyStage.Playing)
            await Server.WaitPost(() => Party.Eliminate(Body(players[1].Session), "NanoPartyHostSaw", true));

        await RunTicksSync(3);
        await Server.WaitAssertion(() => Assert.That(Party.Stop(null)));
        await RunTicksSync(5);
        Assert.Multiple(() =>
        {
            Assert.That(Party.IsOnAir, Is.False);
            foreach (var (session, body) in players)
            {
                Assert.That(session.AttachedEntity, Is.EqualTo(body));
                Assert.That(SMetaData(body).EntityPaused, Is.False);
            }
        });
    }

    [TestCase("MechRipley")]
    [TestCase("CryoPod")]
    [TestCase("LockerSteel")]
    public async Task ContainedBodyReturnsInside(string prototype)
    {
        var players = await CreatePlayers(2);
        var body = players[0].Body;
        EntityUid holder = default;
        await Server.WaitAssertion(() =>
        {
            holder = SSpawnAtPosition(prototype, SComp<TransformComponent>(body).Coordinates);
            var inside = prototype switch
            {
                "MechRipley" => Server.System<MechSystem>().TryInsert(holder, body),
                "CryoPod" => Server.System<CryoPodSystem>().InsertBody(holder, body, SComp<CryoPodComponent>(holder)),
                _ => Server.System<EntityStorageSystem>().Insert(body, holder),
            };
            Assert.That(inside);
        });
        await RunTicksSync(5);
        CheckInside(body, holder);

        await Play(players.Select(player => player.Session), Saws);
        Assert.That(SMetaData(body).EntityPaused, "The real body is not put away");
        Assert.That(SHasComp<MechPilotComponent>(body), Is.False);

        await Server.WaitPost(() => Party.Stop(null));
        await RunTicksSync(5);
        Assert.That(players[0].Session.AttachedEntity, Is.EqualTo(body));
        Assert.That(SMetaData(body).EntityPaused, Is.False);
        CheckInside(body, holder);
    }

    private void CheckInside(EntityUid body, EntityUid holder)
    {
        Assert.That(Server.System<SharedContainerSystem>().TryGetContainingContainer(body, out var container), "The body is outside");
        Assert.Multiple(() =>
        {
            Assert.That(container!.Owner, Is.EqualTo(holder));
            Assert.That(SHasComp<MechPilotComponent>(body), Is.EqualTo(SHasComp<MechComponent>(holder)));
            Assert.That(SHasComp<RelayInputMoverComponent>(body), Is.EqualTo(SHasComp<MechComponent>(holder)));
            Assert.That(SHasComp<InsideCryoPodComponent>(body), Is.EqualTo(SHasComp<CryoPodComponent>(holder)));
            Assert.That(SHasComp<InsideEntityStorageComponent>(body), Is.EqualTo(SHasComp<EntityStorageComponent>(holder)));
        });
    }

    [Test]
    public async Task StationAiReturnsToCore()
    {
        var players = await CreatePlayers(2);
        var session = players[0].Session;
        EntityUid core = default;
        EntityUid brain = default;
        await Server.WaitAssertion(() =>
        {
            var place = SComp<TransformComponent>(players[0].Body).Coordinates;
            core = SSpawnAtPosition("PlayerStationAiEmpty", place);
            brain = SSpawnAtPosition("StationAiBrain", place);
            var containers = Server.System<SharedContainerSystem>();
            Assert.That(containers.Insert(brain, containers.GetContainer(core, StationAiCoreComponent.Container)));
            Minds.TransferTo(Minds.GetMind(players[0].Body)!.Value, brain);
        });
        await RunTicksSync(5);
        Assert.That(session.AttachedEntity, Is.EqualTo(brain));

        await Play(players.Select(player => player.Session), Saws);
        Assert.That(session.AttachedEntity, Is.EqualTo(Body(session)));

        await Server.WaitPost(() => Party.Stop(null));
        await RunTicksSync(5);
        Assert.That(session.AttachedEntity, Is.EqualTo(brain));
        Assert.That(Server.System<SharedStationAiSystem>().TryGetHeld(new Entity<StationAiCoreComponent?>(core, null), out var held), "The core is empty");
        Assert.That(held, Is.EqualTo(brain));
        Assert.That(SHasComp<RelayInputMoverComponent>(brain), "The AI cannot move its eye");
    }

    [Test]
    public async Task LostContainerLeavesBodyOutside()
    {
        var players = await CreatePlayers(2);
        var body = players[0].Body;
        EntityUid locker = default;
        await Server.WaitAssertion(() =>
        {
            locker = SSpawnAtPosition("LockerSteel", SComp<TransformComponent>(body).Coordinates);
            Assert.That(Server.System<EntityStorageSystem>().Insert(body, locker));
        });
        await Play(players.Select(player => player.Session), Saws);
        await Server.WaitPost(() => SDeleteNow(locker));
        await Server.WaitPost(() => Party.Stop(null));
        await RunTicksSync(5);
        Assert.Multiple(() =>
        {
            Assert.That(players[0].Session.AttachedEntity, Is.EqualTo(body));
            Assert.That(SMetaData(body).EntityPaused, Is.False);
            Assert.That(Server.System<SharedContainerSystem>().IsEntityInContainer(body), Is.False);
        });
    }

    [Test]
    public async Task ObserversReturnToGhosts()
    {
        var players = await CreatePlayers(2);
        EntityUid ghost = default;
        var place = SComp<TransformComponent>(players[1].Body).Coordinates;
        await Server.WaitPost(() =>
        {
            var mind = Minds.GetMind(players[1].Body)!.Value;
            ghost = Server.System<Content.Server.Ghost.GhostSystem>().SpawnGhost(mind, players[1].Body)!.Value;
        });
        await RunTicksSync(5);
        Assert.That(players[1].Session.AttachedEntity, Is.EqualTo(ghost));

        await Play(players.Select(player => player.Session), Plates);
        Assert.That(players[1].Session.AttachedEntity, Is.EqualTo(Body(players[1].Session)));

        await Server.WaitPost(() => Party.Stop(null));
        await RunTicksSync(5);
        var returned = players[1].Session.AttachedEntity!.Value;
        Assert.Multiple(() =>
        {
            Assert.That(SHasComp<GhostComponent>(returned));
            Assert.That(SComp<TransformComponent>(returned).Coordinates.EntityId, Is.EqualTo(place.EntityId), "The ghost came back to another place");
            Assert.That(SDeleted(players[1].Body), Is.False);
        });
    }

    [Test]
    public async Task LostBodyLeavesGhost()
    {
        var players = await CreatePlayers(2);
        await Play(players.Select(player => player.Session), Saws);
        await Server.WaitPost(() => SDeleteNow(players[1].Body));
        await RunTicksSync(3);
        Assert.That(Party.IsOnAir);

        await Server.WaitPost(() => Party.Stop(null));
        await RunTicksSync(5);
        Assert.Multiple(() =>
        {
            Assert.That(players[0].Session.AttachedEntity, Is.EqualTo(players[0].Body));
            Assert.That(SHasComp<GhostComponent>(players[1].Session.AttachedEntity!.Value), "The player is left with nothing");
        });
    }

    [Test]
    public async Task ContestantsCannotLeave()
    {
        var players = await CreatePlayers(3);
        await Play(players.Select(player => player.Session), Plates);
        var session = players[1].Session;
        await Server.WaitAssertion(() =>
        {
            Assert.That(Minds.TryGetMind(session, out var mind, out _));
            var attempt = new GhostAttemptEvent(mind);
            SEntMan.EventBus.RaiseLocalEvent(Body(session), ref attempt);
            Assert.That(attempt.Cancelled, "A contestant can ghost out");

            Server.System<MobStateSystem>().ChangeMobState(Body(session), MobState.Critical);
            Assert.That(Get(session).Status, Is.EqualTo(NanoPartyContestantStatus.Out), "Critical state is not the end");
            Assert.That(Server.System<MobStateSystem>().IsDead(Body(session)));
        });
        await RunTicksSync(3);
        Assert.That(SHasComp<NanoPartySpectatorComponent>(session.AttachedEntity!.Value));
        Assert.That(Show.Stage, Is.EqualTo(NanoPartyStage.Playing));
    }

    [Test]
    public async Task RoundEndStopsShow()
    {
        var players = await CreatePlayers(2);
        await Play(players.Select(player => player.Session), Saws);
        await Server.WaitPost(() => Server.System<ServerGameTicker>().EndRound());
        await RunTicksSync(5);
        Assert.That(Party.IsOnAir, Is.False);
        Assert.That(players.All(player => player.Session.AttachedEntity == player.Body));

        await Server.WaitPost(() => Server.System<ServerGameTicker>().RestartRound());
        await RunTicksSync(10);
        Assert.That(Party.Contestants, Is.Empty);
    }

    [Test]
    public async Task BadRequestsAreRefused()
    {
        var players = await CreatePlayers(2);
        var users = players.Select(player => player.Session.UserId).ToArray();
        await Server.WaitAssertion(() =>
        {
            Assert.That(Party.TryStart(null, users, [], default, out var error), Is.False);
            Assert.That(error, Is.Not.Null);
            Assert.That(Party.TryStart(null, users, ["MobHuman"], default, out _), Is.False, "Anything can be a test");
            Assert.That(Party.TryStart(null, [], [Saws], default, out _), Is.False);
            Assert.That(Party.TryStart(null, users, [Saws], default, out _));
            Assert.That(Party.TryStart(null, users, [Saws], default, out _), Is.False, "Two shows at once");
        });
    }

    [Test]
    public async Task ArenasAreClosed()
    {
        var players = await CreatePlayers(2);
        await Start(players.Select(player => player.Session), Party.GetTests().Select(test => test.Id).ToArray());
        var count = Party.GetTests().Count;
        for (var i = 0; i < count; i++)
        {
            await Server.WaitPost(() => Show.StageEnd = SGameTiming.CurTime);
            await RunTicksSync(3);
            await Server.WaitAssertion(() =>
            {
                var map = Server.System<SharedMapSystem>();
                var grid = SComp<MapGridComponent>(Arena.Grid);
                var open = new Queue<Vector2i>(Arena.GetMarks(NanoPartySystem.SpawnMark));
                Assert.That(open, Is.Not.Empty);
                var seen = open.ToHashSet();
                while (open.TryDequeue(out var tile))
                {
                    Assert.That(map.TryGetTileRef(Arena.Grid, grid, tile, out var known) && !known.Tile.IsEmpty,
                        $"{Show.Test}: contestants can walk out at {tile}");
                    foreach (var way in new[] { Vector2i.Up, Vector2i.Down, Vector2i.Left, Vector2i.Right })
                    {
                        if (!Arena.Solid.Contains(tile + way) && seen.Add(tile + way))
                            open.Enqueue(tile + way);
                    }
                }

                foreach (var wall in Arena.Solid)
                {
                    Assert.That(map.GetAnchoredEntities(Arena.Grid, grid, wall), Is.Not.Empty, $"{Show.Test}: no wall at {wall}");
                }
            });

            await Skip(NanoPartyStage.Countdown);
            await Skip(NanoPartyStage.Playing);
            await Skip(NanoPartyStage.Results);
        }
    }
}
