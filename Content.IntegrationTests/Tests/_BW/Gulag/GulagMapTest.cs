using Content.Server._BW.Gulag.Components;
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
                    var hasProcessor = false;
                    var processorQuery = entManager.AllEntityQueryEnumerator<GulagOreProcessorComponent, TransformComponent>();
                    while (processorQuery.MoveNext(out _, out _, out var xform))
                    {
                        if (xform.MapID == mapId)
                        {
                            hasProcessor = true;
                            break;
                        }
                    }

                    Assert.That(hasProcessor, Is.True, "Gulag map must have at least one GulagOreProcessor.");

                    var hasSpawn = false;
                    var spawnQuery = entManager.AllEntityQueryEnumerator<GulagSpawnPointComponent, TransformComponent>();
                    while (spawnQuery.MoveNext(out _, out _, out var xform))
                    {
                        if (xform.MapID == mapId)
                        {
                            hasSpawn = true;
                            break;
                        }
                    }

                    Assert.That(hasSpawn, Is.True, "Gulag map must have at least one GulagSpawnPoint.");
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
