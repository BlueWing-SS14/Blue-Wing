using Content.Server._BW.Gulag.Components;
using Content.Shared.Materials;
using Content.Shared.Mining;
using Content.Shared.Random;
using Content.Shared.Shuttles.Components;
using Content.Shared.Station.Components;
using Content.Shared.StationTeleporter.Components;
using Content.Shared.Tag;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._BW.Gulag;

[TestFixture]
[Category("MapTests")]
public sealed class GulagMapTest
{
    private static readonly ResPath GulagMap = new("/Maps/_BW/Gulag/gulag.yml");
    private static readonly ProtoId<TagPrototype> OreTag = "Ore";
    private static readonly ProtoId<WeightedRandomOrePrototype> GulagOreDistribution = "RandomGulagOreDistributionStandard";

    [Test]
    public async Task GulagMapLoads()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entManager = server.ResolveDependency<IEntityManager>();
        var protoManager = server.ResolveDependency<IPrototypeManager>();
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

                var oreProcessor = FindEntityOnMap<GulagOreProcessorComponent>(entManager, mapId);
                var spawnPoint = FindEntityOnMap<GulagSpawnPointComponent>(entManager, mapId);

                Assert.Multiple(() =>
                {
                    Assert.That(oreProcessor, Is.Not.Null,
                        "Gulag map must have at least one GulagOreProcessor.");
                    if (oreProcessor is { } processorUid)
                    {
                        Assert.That(entManager.TryGetComponent<MaterialStorageComponent>(processorUid, out var storage), Is.True,
                            "GulagOreProcessor must have a MaterialStorageComponent.");
                        Assert.That(storage?.CanEjectStoredMaterials, Is.False,
                            "GulagOreProcessor must not allow ejecting stored materials.");
                        Assert.That(storage?.Whitelist?.Tags, Does.Contain(OreTag),
                            "GulagOreProcessor MaterialStorageComponent whitelist must include the Ore tag.");

                        Assert.That(entManager.TryGetComponent<GulagOreProcessorComponent>(processorUid, out var processor), Is.True,
                            "GulagOreProcessor must have a GulagOreProcessorComponent.");
                        Assert.That(processor!.MaterialTimeReductions, Is.Not.Empty,
                            "GulagOreProcessor must configure material time reductions.");

                        var configuredMaterials = new HashSet<string>();
                        foreach (var (materialId, secondsPerUnit) in processor.MaterialTimeReductions)
                        {
                            Assert.That(double.IsFinite(secondsPerUnit) && secondsPerUnit > 0, Is.True,
                                $"GulagOreProcessor reduction for material '{materialId}' must be finite and positive.");
                            configuredMaterials.Add(materialId.Id);
                        }

                        var distribution = protoManager.Index(GulagOreDistribution);
                        foreach (var oreId in distribution.Weights.Keys)
                        {
                            var ore = protoManager.Index<OrePrototype>(oreId);
                            Assert.That(ore.OreEntity, Is.Not.Null,
                                $"Gulag ore '{oreId}' must specify an OreEntity.");
                            var oreEntProto = protoManager.Index(ore.OreEntity!.Value);
                            Assert.That(oreEntProto.TryGetComponent<PhysicalCompositionComponent>(out var composition, entManager.ComponentFactory), Is.True,
                                $"Gulag ore entity '{oreEntProto.ID}' must have PhysicalCompositionComponent.");
                            foreach (var materialId in composition!.MaterialComposition.Keys)
                            {
                                Assert.That(configuredMaterials.Contains(materialId), Is.True,
                                    $"GulagOreProcessor must configure time reduction for material '{materialId}' from ore '{oreId}'.");
                            }
                        }
                    }

                    Assert.That(spawnPoint, Is.Not.Null,
                        "Gulag map must have at least one GulagSpawnPoint.");
                    if (spawnPoint is { } spawnUid)
                    {
                        Assert.That(entManager.GetComponent<TransformComponent>(spawnUid).GridUid, Is.EqualTo(grid!.Value.Owner),
                            "GulagSpawnPoint must be attached to the loaded gulag grid.");
                    }

                    Assert.That(HasEntityOnMap<BecomesStationComponent>(entManager, mapId), Is.False,
                        "Gulag map must not contain BecomesStationComponent.");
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
        return FindEntityOnMap<T>(entManager, mapId) is not null;
    }

    private static EntityUid? FindEntityOnMap<T>(IEntityManager entManager, MapId mapId) where T : IComponent
    {
        var query = entManager.AllEntityQueryEnumerator<T, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.MapID == mapId)
                return uid;
        }

        return null;
    }
}
