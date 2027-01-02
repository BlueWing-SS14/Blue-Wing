using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Power.Components;
using Content.Server.Station.Systems;
using Content.Shared._BW.Economy;
using Content.Shared.Maps;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._BW.Economy;

/// <summary>
/// Checks where ATMs go in a short corridor with walls around it. The stations are checked by PostMapInitTest.
/// </summary>
[TestFixture]
public sealed class StationAtmTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Dirty = true };

    private const string StationId = "StationAtmTestStation";
    private const int Length = 9;
    private const int Width = 3;

    [TestPrototypes]
    private const string TestPrototypes = $@"
- type: entity
  parent: BaseStation
  id: {StationId}
  components:
  - type: Transform
  - type: StationAtms
    atm: BankAtmWallmount
    corridors: [ AreaHallway ]

- type: gameMap
  id: {StationId}
  minPlayers: 0
  mapName: {StationId}
  mapPath: /Maps/Test/empty.yml
  stations:
    Station:
      mapNameTemplate: {StationId}
      stationProto: {StationId}
      components: []
";

    [Test]
    public async Task TakesFreePoweredWall([Values] bool initialized)
    {
        var atms = await GetAtms((server, grid) => Spawn(server, grid, "CableApcExtension", new Vector2i(4, 1)), initialized);
        Assert.That(atms, Has.Count.EqualTo(1));
        var (wall, direction, powered) = atms[0];
        Assert.Multiple(() =>
        {
            Assert.That(powered);
            Assert.That(wall.Y, Is.EqualTo(-1).Or.EqualTo(Width));
            Assert.That(direction, Is.EqualTo(wall.Y == -1 ? Direction.North : Direction.South));
        });
    }

    [Test]
    public async Task SkipsBusyWalls()
    {
        var free = new Vector2i(3, Width);
        var wallMounts = new[] { "PosterLegitNanotrasenLogo", "RandomPosterLegit", "SignDirectionalEvac" };
        var atms = await GetAtms((server, grid) =>
        {
            Spawn(server, grid, "CableApcExtension", new Vector2i(4, 1));
            for (var x = 0; x < Length; x++)
            {
                // things that hang on walls on one side, lockers in front of the other
                Spawn(server, grid, "LockerFreezer", new Vector2i(x, 0));
                if (x != free.X)
                    Spawn(server, grid, wallMounts[x % wallMounts.Length], new Vector2i(x, Width));
            }

            Spawn(server, grid, "PosterLegitNanotrasenLogo", new Vector2i(-1, 1));
            Spawn(server, grid, "PosterLegitNanotrasenLogo", new Vector2i(-1, 2));
            Spawn(server, grid, "PosterLegitNanotrasenLogo", new Vector2i(Length, 1));
            Spawn(server, grid, "PosterLegitNanotrasenLogo", new Vector2i(Length, 2));
        });
        Assert.That(atms.Select(atm => atm.Wall), Is.EqualTo(new[] { free }));
    }

    [Test]
    public async Task NeedsPower()
    {
        Assert.That(await GetAtms((_, _) => { }), Is.Empty);
    }

    private async Task<List<(Vector2i Wall, Direction Direction, bool Powered)>> GetAtms(Action<IEntityManager, EntityUid> setup, bool initialized = false)
    {
        // a round sets up its stations before initializing the map
        var data = await Pair.CreateTestMap(initialized);
        var atms = new List<(Vector2i, Direction, bool)>();
        await Server.WaitPost(() =>
        {
            var map = Server.System<SharedMapSystem>();
            var grid = data.Grid;
            var floor = new Tile(Server.ResolveDependency<ITileDefinitionManager>()["FloorSteel"].TileId);
            for (var x = -1; x <= Length; x++)
            {
                for (var y = -1; y <= Width; y++)
                {
                    var tile = new Vector2i(x, y);
                    map.SetTile(grid, tile, floor);
                    var inside = x is >= 0 and < Length && y is >= 0 and < Width;
                    Spawn(SEntMan, grid, inside ? "AreaHallway" : "WallSolid", tile);
                }
            }

            setup(SEntMan, grid);
            var gameMap = Server.ResolveDependency<IPrototypeManager>().Index<GameMapPrototype>(StationId);
            Server.System<ServerStationSystem>().InitializeNewStation(gameMap.Stations["Station"], [grid], StationId, gameMap);

            if (!initialized)
                map.InitializeMap(data.MapId);

            var query = SEntMan.EntityQueryEnumerator<BankAtmComponent, TransformComponent, ExtensionCableReceiverComponent>();
            while (query.MoveNext(out _, out var xform, out var receiver))
            {
                if (xform.GridUid == grid.Owner)
                    atms.Add((map.TileIndicesFor(grid, xform.Coordinates), xform.LocalRotation.GetCardinalDir(), receiver.Provider != null));
            }
        });
        return atms;
    }

    private static void Spawn(IEntityManager entities, EntityUid grid, string prototype, Vector2i tile)
        => entities.SpawnEntity(prototype, new EntityCoordinates(grid, tile.X + 0.5f, tile.Y + 0.5f));
}
