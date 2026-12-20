using Content.Server._BW.Gulag.Components;
using Content.Shared.Shuttles.Components;
using Content.Shared.Station.Components;
using Content.Shared.StationTeleporter.Components;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._BW.Gulag;

[TestFixture]
[Category("MapTests")]
public sealed class GulagMapTest
{
    private static readonly ResPath GulagMap = new("/Maps/_BW/Gulag/gulag.yml");

    [Test]
    public async Task GulagMapLoads()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entManager = server.ResolveDependency<IEntityManager>();
        var mapLoader = entManager.System<MapLoaderSystem>();
        var mapSystem = entManager.System<SharedMapSystem>();

        Entity<MapGridComponent>? grid = null;

        await server.WaitAssertion(() =>
        {
            mapSystem.CreateMap(out var mapId, runMapInit: false);
            try
            {
                Assert.That(mapLoader.TryLoadGrid(mapId, GulagMap, out grid), Is.True);
                Assert.That(grid, Is.Not.Null);

                Assert.Multiple(() =>
                {
                    Assert.That(HasEntityOnMap<GulagOreProcessorComponent>(entManager, mapId), Is.True,
                        "Gulag map must have at least one GulagOreProcessor.");
                    Assert.That(HasEntityOnMap<GulagSpawnPointComponent>(entManager, mapId), Is.True,
                        "Gulag map must have at least one GulagSpawnPoint.");
                    Assert.That(HasEntityOnMap<BecomesStationComponent>(entManager, mapId), Is.False,
                        "Gulag map must not contain BecomesStationComponent.");
                    Assert.That(HasEntityOnMap<ShuttleComponent>(entManager, mapId), Is.False,
                        "Gulag map must not contain ShuttleComponent.");
                    Assert.That(HasEntityOnMap<FTLComponent>(entManager, mapId), Is.False,
                        "Gulag map must not contain FTLComponent.");
                    Assert.That(HasEntityOnMap<StationTeleporterComponent>(entManager, mapId), Is.False,
                        "Gulag map must not contain StationTeleporterComponent.");
                });
            }
            finally
            {
                if (mapId != MapId.Nullspace)
                    mapSystem.DeleteMap(mapId);
            }
        });

        await pair.CleanReturnAsync();
    }

    private static bool HasEntityOnMap<T>(IEntityManager entManager, MapId mapId) where T : IComponent
    {
        var query = entManager.AllEntityQueryEnumerator<T, TransformComponent>();
        while (query.MoveNext(out _, out _, out var xform))
        {
            if (xform.MapID == mapId)
                return true;
        }

        return false;
    }
}
