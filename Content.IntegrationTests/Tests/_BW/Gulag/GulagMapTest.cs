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
                    var processorQuery = entManager.AllEntityQueryEnumerator<GulagOreProcessorComponent>();
                    Assert.That(processorQuery.MoveNext(out _, out _), Is.True, "Gulag map must have at least one GulagOreProcessor.");

                    var spawnQuery = entManager.AllEntityQueryEnumerator<GulagSpawnPointComponent>();
                    Assert.That(spawnQuery.MoveNext(out _, out _), Is.True, "Gulag map must have at least one GulagSpawnPoint.");

                    Assert.That(entManager.Count<BecomesStationComponent>(), Is.EqualTo(0), "Gulag map must not contain BecomesStationComponent.");
                    Assert.That(entManager.Count<ShuttleComponent>(), Is.EqualTo(0), "Gulag map must not contain ShuttleComponent.");
                    Assert.That(entManager.Count<FTLComponent>(), Is.EqualTo(0), "Gulag map must not contain FTLComponent.");
                    Assert.That(entManager.Count<StationTeleporterComponent>(), Is.EqualTo(0), "Gulag map must not contain StationTeleporterComponent.");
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
}
