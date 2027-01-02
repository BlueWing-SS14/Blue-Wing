using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Utility;
using Content.Server.Administration.Systems;
using Content.Server.GameTicking;
using Content.Server.Power.Components; // BW
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Content.Shared._BW.Economy; // BW
using Content.Shared.CCVar;
using Content.Shared.Maps;
using Content.Shared.Roles;
using Content.Shared.Shuttles.Components;
using Content.Shared.Spawners.Components;
using Content.Shared.Station.Components;
using Content.Trauma.Server._BW.Economy; // BW
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Markdown.Mapping;
using Robust.Shared.Serialization.Markdown.Sequence;
using Robust.Shared.Serialization.Markdown.Value;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests
{
    [TestFixture, Category("MapTests")] // Trauma - only run these in map tests job
    public sealed class PostMapInitTest : GameTest
    {
        public override PoolSettings PoolSettings => new(); // BW

        // BW: these tests leave stations and other entities behind
        private static PoolSettings ResetAfterLoad => new() { Dirty = true };

        private static readonly string[] NoSpawnMaps =
        {
            "CentComm",
            "Dart"
        };

        // BW: maps without corridors
        private static readonly string[] NoAtmMaps =
        {
            "Barratry",
            "Core",
            "Dev",
            "Lavatest",
            "Submarine"
        };

        private static readonly string[] Grids =
        {
            "/Maps/_Trauma/centcomm.yml", // Trauma
            AdminTestArenaSystem.ArenaMapPath
        };

        /// <summary>
        /// A dictionary linking maps to collections of entity prototype ids that should be exempt from "DoNotMap" restrictions.
        /// </summary>
        /// <remarks>
        /// This declares that the listed entity prototypes are allowed to be present on the map
        /// despite being categorized as "DoNotMap", while any unlisted prototypes will still
        /// cause the test to fail.
        /// </remarks>
        private static readonly Dictionary<string, HashSet<EntProtoId>> DoNotMapWhitelistSpecific = new()
        {
            // <Trauma>
            {"/Maps/_Trauma/gate.yml", ["ShuttleGunPerforator"]},
            {"/Maps/_Goobstation/Nonstations/wizden.yml", ["RubberStampWizard"]},
            {"/Maps/_Trauma/Shuttles/ShuttleEvent/instigator.yml", ["ShuttleGunFriendship"]},
            {"/Maps/_Lavaland/Lavaland/ruin_toyshop.yml", ["GoldenBikeHorn", "ClothingHeadHatCatEars"]},
            {"/Maps/_Trauma/bagel.yml", ["RubberStampMime"]},
            {"/Maps/_Trauma/kettle.yml", ["RubberStampSyndicate"]}, // exterior rocks loot
            // </Trauma>
            {"/Maps/Shuttles/ShuttleEvent/honki.yml", ["GoldenBikeHorn", "RubberStampClown"]},
            {"/Maps/Shuttles/ShuttleEvent/syndie_evacpod.yml", ["RubberStampSyndicate"]},
            {"/Maps/Shuttles/ShuttleEvent/cruiser.yml", ["ShuttleGunPerforator"]},
            {"/Maps/Shuttles/ShuttleEvent/instigator.yml", ["ShuttleGunFriendship"]}
        };

        /// <summary>
        /// Maps listed here are given blanket freedom to contain "DoNotMap" entities. Use sparingly.
        /// </summary>
        /// <remarks>
        /// It is also possible to whitelist entire directories here. For example, adding
        /// "/Maps/Shuttles/**" will whitelist all shuttle maps.
        /// </remarks>
        private static readonly string[] DoNotMapWhitelist =
        {
            // <Trauma>
            "/Maps/_Goobstation/Shuttles/consul.yml",
            "/Maps/_Trauma/centcomm.yml",
            // </Trauma>
            "/Maps/Shuttles/AdminSpawn/**" // admin gaming
        };

        /// <summary>
        /// Converts the above globs into regex so your eyes dont bleed trying to add filepaths.
        /// </summary>
        private static readonly Regex[] DoNotMapWhiteListRegexes = DoNotMapWhitelist
            .Select(glob => new Regex(GlobToRegex(glob), RegexOptions.IgnoreCase | RegexOptions.Compiled))
            .ToArray();

        private static readonly string[] GameMaps = GameDataScrounger.PrototypesOfKind<GameMapPrototype>().Where(x => x != PoolManager.TestMap).ToArray();
        // BW start
        private static readonly ResPath[] AllMapFiles = GameDataScrounger.FilesInDirectoryInVfs("/Maps", "*.yml")
            .Where(path => !path.ToString().Contains("/Test/", StringComparison.Ordinal) || IsShuttle(path))
            .ToArray();

        private static bool IsShuttle(ResPath path) =>
            path.ToString().StartsWith("/Maps/Shuttles/", StringComparison.Ordinal);
        // BW end

        private static readonly ProtoId<EntityCategoryPrototype> DoNotMapCategory = "DoNotMap";

        /// <summary>
        /// Asserts that specific files have been saved as grids and not maps.
        /// </summary>
        [PairConfig(nameof(ResetAfterLoad))]
        [Test, TestCaseSource(nameof(Grids))]
        [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.GridFill), false)]
        public async Task GridsLoadableTest(string mapFile)
        {
            var pair = Pair;
            var server = pair.Server;

            var entManager = server.ResolveDependency<IEntityManager>();
            var mapLoader = entManager.System<MapLoaderSystem>();
            var mapSystem = entManager.System<SharedMapSystem>();
            var path = new ResPath(mapFile);

            await server.WaitPost(() =>
            {
                mapSystem.CreateMap(out var mapId);
                try
                {
                    Assert.That(mapLoader.TryLoadGrid(mapId, path, out var grid));
                }
                catch (Exception ex)
                {
                    throw new Exception($"Failed to load map {mapFile}, was it saved as a map instead of a grid?", ex);
                }

                mapSystem.DeleteMap(mapId);
            });
        }

        // BW start
        /// <summary>
        /// Asserts that map files are saved before map init, have no DoNotMap entities and are loadable.
        /// Shuttles must also be saved as grids and not maps.
        /// </summary>
        [Test, TestCaseSource(nameof(AllMapFiles))]
        [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.GridFill), false)]
        [RunOnSide(Side.Server)]
        public void MapFileTest(ResPath path)
        {
            var loader = Server.System<MapLoaderSystem>();
            Assert.That(loader.TryReadFile(path, out var data), $"Failed to read {path}");

            // Loading modifies the data, so check it first.
            CheckDoNotMap(path, data, SProtoMan);
            Assert.That(IsPreInit(data), $"Map {path} was saved postmapinit");

            var shuttle = IsShuttle(path);
            if (!shuttle && SProtoMan.EnumeratePrototypes<GameMapPrototype>().Any(p => p.MapPath == path))
                return; // Loaded by GameMapsLoadableTest.

            var mapSystem = Server.System<SharedMapSystem>();
            var baseline = SEntMan.GetEntities().ToHashSet();
            var options = new MapLoadOptions
            {
                DeserializationOptions = { InitializeMaps = true, LogOrphanedGrids = false },
            };
            if (shuttle)
            {
                mapSystem.CreateMap(out var target);
                options.MergeMap = target;
                options.ExpectedCategory = FileCategory.Grid;
            }

            Assert.That(loader.TryLoadGeneric(data, path.ToString(), out var result, options), $"Failed to load {path}");
            if (shuttle)
                Assert.That(result.Grids, Has.Count.EqualTo(1), $"Expected one shuttle grid in {path}");

            foreach (var map in result.Maps)
                SEntMan.DeleteEntity(map);
            if (options.MergeMap is { } mergeMap)
                mapSystem.DeleteMap(mergeMap);

            // Map init can also spawn entities outside of the map.
            foreach (var uid in SEntMan.GetEntities().Where(uid => !baseline.Contains(uid)).ToArray())
            {
                if (SEntMan.EntityExists(uid))
                    SEntMan.DeleteEntity(uid);
            }
        }

        /// <summary>
        /// Asserts that <see cref="IsPreInit"/> can tell whether a map was initialized before saving.
        /// </summary>
        [Test, RunOnSide(Side.Server)]
        public void PreInitDetectionTest()
        {
            var loader = Server.System<MapLoaderSystem>();
            var mapSystem = Server.System<SharedMapSystem>();
            var path = new ResPath($"{nameof(PreInitDetectionTest)}.yml");
            mapSystem.CreateMap(out var id, runMapInit: false);
            try
            {
                SEntMan.Spawn(null, new MapCoordinates(0, 0, id));
                Assert.That(loader.TrySaveMap(id, path));
                Assert.That(loader.TryReadFile(path, out var before));
                Assert.That(IsPreInit(before));

                mapSystem.InitializeMap(id);
                Assert.That(loader.TrySaveMap(id, path));
                Assert.That(loader.TryReadFile(path, out var after));
                Assert.That(IsPreInit(after), Is.False);
            }
            finally
            {
                mapSystem.DeleteMap(id);
            }
        }
        // BW end

        private bool IsWhitelistedForMap(EntProtoId protoId, ResPath map)
        {
            if (!DoNotMapWhitelistSpecific.TryGetValue(map.ToString(), out var allowedProtos))
                return false;

            return allowedProtos.Contains(protoId);
        }

        /// <summary>
        /// Check that maps do not have any entities that belong to the DoNotMap entity category
        /// </summary>
        private void CheckDoNotMap(ResPath map, MappingDataNode node, IPrototypeManager protoManager) // BW
        {
            foreach (var regex in DoNotMapWhiteListRegexes)
            {
                if (regex.IsMatch(map.ToString()))
                    return;
            }

            var yamlEntities = node.Get<SequenceDataNode>("entities");
            var dnmCategory = protoManager.Index(DoNotMapCategory);

            // Make a set containing all the specific whitelisted proto ids for this map
            HashSet<EntProtoId> unusedExemptions = DoNotMapWhitelistSpecific.TryGetValue(map.ToString(), out var exemptions) ? new(exemptions) : [];
            Assert.Multiple(() =>
            {
                foreach (var yamlEntity in yamlEntities.Cast<MappingDataNode>())
                {
                    var protoId = yamlEntity.Get<ValueDataNode>("proto").Value;

                    // This doesn't properly handle prototype migrations, but thats not a significant issue.
                    if (!protoManager.TryIndex(protoId, out var proto))
                        continue;

                    if (proto.Categories.Contains(dnmCategory) && !IsWhitelistedForMap(protoId, map))
                        Assert.Fail($"Map {map} contains entities in the DO NOT MAP category ({proto.Name} {proto.ID})");

                    // The proto id is used on this map, so remove it from the set
                    unusedExemptions.Remove(protoId);
                }
            });

            // If there are any proto ids left, they must not have been used in the map!
            Assert.That(unusedExemptions, Is.Empty,
                $"Map {map} has DO NOT MAP entities whitelisted that are not present in the map: {string.Join(", ", unusedExemptions)}");
        }

        private static bool IsPreInit(MappingDataNode data) // BW
        {
            var meta = data.Get<MappingDataNode>("meta");
            if (meta.Get<ValueDataNode>("format").AsInt() < 7)
                return !meta.Get<ValueDataNode>("postmapinit").AsBool();

            // Since v7 this is stored on the map entities.
            var maps = data.Get<SequenceDataNode>("maps").Cast<ValueDataNode>().Select(n => n.AsInt()).ToHashSet();
            if (maps.Count == 0)
                return true;

            foreach (var group in data.Get<SequenceDataNode>("entities").Cast<MappingDataNode>())
            {
                foreach (var entity in group.Get<SequenceDataNode>("entities").Cast<MappingDataNode>())
                {
                    if (!maps.Remove(entity.Get<ValueDataNode>("uid").AsInt()))
                        continue;

                    if (entity.TryGet<ValueDataNode>("mapInit", out var initialized) && initialized.AsBool())
                        return false;
                    if (maps.Count == 0)
                        return true;
                }
            }

            Assert.Fail($"Missing map entities: {string.Join(", ", maps)}");
            return false;
        }

        [PairConfig(nameof(ResetAfterLoad))]
        [Test, TestCaseSource(nameof(GameMaps)), Category("GameMapTests")] // BW
        [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.GridFill), false)]
        public async Task GameMapsLoadableTest(string mapProto)
        {
            var pair = Pair;
            var server = pair.Server;

            var entManager = server.ResolveDependency<IEntityManager>();
            var mapLoader = entManager.System<MapLoaderSystem>();
            var mapSystem = entManager.System<SharedMapSystem>();
            var protoManager = server.ResolveDependency<IPrototypeManager>();
            var ticker = entManager.EntitySysManager.GetEntitySystem<ServerGameTicker>();
            var shuttleSystem = entManager.EntitySysManager.GetEntitySystem<ShuttleSystem>();

            await server.WaitPost(() =>
            {
                MapId mapId;
                try
                {
                    var opts = DeserializationOptions.Default with { InitializeMaps = true };
                    ticker.LoadGameMap(protoManager.Index<GameMapPrototype>(mapProto), out mapId, opts);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Failed to load map {mapProto}", ex);
                }

                mapSystem.CreateMap(out var shuttleMap);
                var largest = 0f;
                EntityUid? targetGrid = null;
                var memberQuery = entManager.GetEntityQuery<StationMemberComponent>();

                var grids = mapSystem.GetAllGrids(mapId).ToList();
                var gridUids = grids.Select(o => o.Owner).ToList();
                targetGrid = gridUids.First();

                foreach (var grid in grids)
                {
                    var gridEnt = grid.Owner;
                    if (!memberQuery.HasComponent(gridEnt))
                        continue;

                    var area = grid.Comp.LocalAABB.Width * grid.Comp.LocalAABB.Height;

                    if (area > largest)
                    {
                        largest = area;
                        targetGrid = gridEnt;
                    }
                }

                // Test shuttle can dock.
                // This is done inside gamemap test because loading the map takes ages and we already have it.
                var station = entManager.GetComponent<StationMemberComponent>(targetGrid!.Value).Station;
                if (entManager.TryGetComponent<StationEmergencyShuttleComponent>(station, out var stationEvac))
                {
                    var shuttlePath = stationEvac.EmergencyShuttlePath;
                    Assert.That(mapLoader.TryLoadGrid(shuttleMap, shuttlePath, out var shuttle),
                        $"Failed to load {shuttlePath}");

                    Assert.That(
                        shuttleSystem.TryFTLDock(shuttle!.Value.Owner,
                            entManager.GetComponent<ShuttleComponent>(shuttle!.Value.Owner),
                            targetGrid.Value),
                        $"Unable to dock {shuttlePath} to {mapProto}");
                }

                mapSystem.DeleteMap(shuttleMap);

                // BW start
                if (entManager.HasComponent<StationAtmsComponent>(station) && !NoAtmMaps.Contains(mapProto))
                {
                    var atms = entManager.EntityQuery<BankAtmComponent, ExtensionCableReceiverComponent>();
                    Assert.That(atms.Any(atm => atm.Item2.Provider != null), $"Found no powered ATMs on {mapProto}");
                }
                // BW end

                if (entManager.HasComponent<StationJobsComponent>(station))
                {
                    // Test that the map has valid latejoin spawn points or container spawn points
                    if (!NoSpawnMaps.Contains(mapProto))
                    {
                        var lateSpawns = 0;

                        lateSpawns += GetCountLateSpawn<SpawnPointComponent>(gridUids, entManager);
                        lateSpawns += GetCountLateSpawn<ContainerSpawnPointComponent>(gridUids, entManager);

                        Assert.That(lateSpawns, Is.GreaterThan(0), $"Found no latejoin spawn points on {mapProto}");
                    }

                    // Test all availableJobs have spawnPoints
                    // This is done inside gamemap test because loading the map takes ages and we already have it.
                    var comp = entManager.GetComponent<StationJobsComponent>(station);
                    var jobs = new HashSet<ProtoId<JobPrototype>>(comp.SetupAvailableJobs.Keys);

                    // <Trauma> the SpawnPointComponent portion of allowing ExtraJobs to work on spawners
                    var spawnPoints = new List<ProtoId<JobPrototype>>();
                    foreach (var spawnPoint in entManager.EntityQuery<SpawnPointComponent>())
                    {
                        if (spawnPoint.SpawnType is not (SpawnPointType.Job or SpawnPointType.Unset) ||
                            spawnPoint.Job == null && spawnPoint.ExtraJobs.Count == 0)
                            continue;
                        if (spawnPoint.Job != null)
                            spawnPoints.Add(spawnPoint.Job.Value);
                        if (spawnPoint.ExtraJobs.Count > 0)
                            spawnPoints.AddRange(spawnPoint.ExtraJobs);
                    }
                    // </Trauma>

                    // <Trauma> - dont allow unused jobs
                    var unused = new List<ProtoId<JobPrototype>>();
                    foreach (var job in spawnPoints)
                    {
                        if (!jobs.Contains(job))
                            unused.Add(job);
                    }
                    Assert.That(unused,
                        Is.Empty,
                        $"Found unused job spawnpoints for {string.Join(", ", unused)} on {mapProto}. Add them to the map prototype or remove them!");
                    // </Trauma>

                    jobs.ExceptWith(spawnPoints);

                    // <Trauma> Replaced this one with a list. It's effectively unchanged from what it was before.
                    spawnPoints.Clear();
                    foreach (var spawnPoint in entManager.EntityQuery<ContainerSpawnPointComponent>())
                    {
                        if (spawnPoint.SpawnType is not (SpawnPointType.Job or SpawnPointType.Unset) || spawnPoint.Job == null)
                            continue;
                        if (spawnPoint.Job != null)
                            spawnPoints.Add(spawnPoint.Job.Value);
                    }
                    // </Trauma>

                    jobs.ExceptWith(spawnPoints);

                    Assert.That(jobs,
                        Is.Empty,
                        $"There is no spawnpoints for {string.Join(", ", jobs)} on {mapProto}.");
                }

                try
                {
                    mapSystem.DeleteMap(mapId);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Failed to delete map {mapProto}", ex);
                }
            });
        }


        private static int GetCountLateSpawn<T>(List<EntityUid> gridUids, IEntityManager entManager)
            where T : ISpawnPoint, IComponent
        {
            var resultCount = 0;
            var queryPoint = entManager.AllEntityQueryEnumerator<T, TransformComponent>();
#nullable enable
            while (queryPoint.MoveNext(out T? comp, out var xform))
            {
                var spawner = (ISpawnPoint)comp;

                if (spawner.SpawnType is not SpawnPointType.LateJoin
                    || xform.GridUid == null
                    || !gridUids.Contains(xform.GridUid.Value))
                {
                    continue;
                }
#nullable disable
                resultCount++;
                break;
            }

            return resultCount;
        }

        /// <summary>
        /// Lets us the convert the filepaths to regex without eyeglaze trying to add new paths.
        /// </summary>
        private static string GlobToRegex(string glob)
        {
            var regex = Regex.Escape(glob)
                .Replace(@"\*\*", "**") // replace **
                .Replace(@"\*", "*")    // replace *
                .Replace("**", ".*")    // ** → match across folders
                .Replace("*", @"[^/]*") // * → match within a single folder
                .Replace(@"\?", ".");   // ? → any single character

            return $"^{regex}$";
        }
    }
}
