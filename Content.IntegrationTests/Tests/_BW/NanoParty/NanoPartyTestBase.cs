#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Server._BW.NanoParty;
using Content.Server.Mind;
using Content.Shared._BW.NanoParty;
using Content.Shared.Mind;
using Robust.Server.GameObjects;
using Robust.Server.Player;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._BW.NanoParty;

public abstract class NanoPartyTestBase : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, DummyTicker = false, Dirty = true };

    protected NanoPartySystem Party => Server.System<NanoPartySystem>();
    protected MindSystem Minds => Server.System<MindSystem>();
    protected TransformSystem Xform => Server.System<TransformSystem>();

    protected NanoPartyShowComponent Show
    {
        get
        {
            Assert.That(Party.TryGetShow(out var show), "There is no show");
            return show.Comp;
        }
    }

    protected NanoPartyArenaComponent Arena => Party.Arena!.Value.Comp2;

    protected async Task<List<(ICommonSession Session, EntityUid Body)>> CreatePlayers(int count, string species = "MobHuman")
    {
        var map = await Pair.CreateTestMap();
        var sessions = new List<ICommonSession> { ServerSession! };
        if (count > 1)
            sessions.AddRange(await Server.AddDummySessions(count - 1));

        await RunTicksSync(5);
        var players = new List<(ICommonSession, EntityUid)>();
        await Server.WaitPost(() =>
        {
            foreach (var session in sessions)
            {
                var body = SSpawnAtPosition(species, map.GridCoords.Offset(new Vector2(players.Count * 0.1f, 0)));
                Minds.WipeMind(session);
                var mind = Minds.CreateMind(session.UserId, SName(body));
                Minds.TransferTo(mind, body);
                players.Add((session, body));
            }
        });
        await RunTicksSync(5);
        Assert.That(players.All(player => player.Item1.AttachedEntity == player.Item2));
        return players;
    }

    protected async Task Start(IEnumerable<ICommonSession> players, EntProtoId[] tests, NanoPartyConditions conditions = default)
    {
        await Server.WaitAssertion(() =>
        {
            var started = Party.TryStart(null, players.Select(player => player.UserId).ToArray(), tests, conditions, out var error);
            Assert.That(started, error);
        });
        await RunTicksSync(5);
        Assert.That(Show.Stage, Is.EqualTo(NanoPartyStage.Opening));
    }

    protected async Task Skip(NanoPartyStage expected)
    {
        await Server.WaitPost(() => Show.StageEnd = SGameTiming.CurTime);
        await RunTicksSync(3);
        Assert.That(Show.Stage, Is.EqualTo(expected));
    }

    protected async Task Play(IEnumerable<ICommonSession> players, params EntProtoId[] tests)
    {
        await Start(players, tests);
        await Skip(NanoPartyStage.Briefing);
        await Skip(NanoPartyStage.Countdown);
        await Skip(NanoPartyStage.Playing);
    }

    protected NanoPartyContestant Get(ICommonSession session)
    {
        return Party.Contestants.Single(contestant => contestant.User == session.UserId);
    }

    protected EntityUid Body(ICommonSession session)
    {
        return Get(session).Body!.Value;
    }

    protected void Put(EntityUid body, Vector2 place)
    {
        Xform.SetCoordinates(body, Arena.At(place));
    }

    protected static Vector2 Center(Vector2i tile)
    {
        return new Vector2(tile.X + 0.5f, tile.Y + 0.5f);
    }

    protected EntityUid? Controlled(ICommonSession session)
    {
        return Minds.TryGetMind(session, out _, out var mind) ? mind.CurrentEntity : null;
    }

    protected EntityUid? Owned(ICommonSession session)
    {
        return Minds.TryGetMind(session, out _, out var mind) ? mind.OwnedEntity : null;
    }
}
