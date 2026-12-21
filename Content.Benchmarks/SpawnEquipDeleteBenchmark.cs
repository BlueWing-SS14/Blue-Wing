using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using Content.Shared.Roles;
using Content.Shared.Station.Systems;
using Robust.Shared.Analyzers;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Benchmarks;

/// <summary>
/// This benchmarks spawns several humans, gives them captain equipment and then deletes them.
/// This measures performance for spawning, deletion, containers, and inventory code.
/// </summary>
[Virtual, MemoryDiagnoser]
public class SpawnEquipDeleteBenchmark : GameBenchmark // BW
{
    private static readonly EntProtoId Mob = "MobHuman";
    private static readonly ProtoId<StartingGearPrototype> CaptainStartingGear = "CaptainGear";

    private StationSpawningSystem _spawnSys = default!;
    private StartingGearPrototype _gear = default!;
    private EntityUid _entity;
    private EntityCoordinates _coords;

    [Params(1, 4, 16, 64)]
    public int N;

    [GlobalSetup]
    public async Task SetupAsync()
    {
        await StartGame();
        var server = Pair.Server;

        var mapData = await Pair.CreateTestMap();
        _coords = mapData.GridCoords;
        _spawnSys = server.System<StationSpawningSystem>();
        _gear = server.ProtoMan.Index(CaptainStartingGear);
    }

    [Benchmark]
    public async Task SpawnDeletePlayer()
    {
        await Pair.Server.WaitPost(() =>
        {
            var server = Pair.Server;
            for (var i = 0; i < N; i++)
            {
                _entity = server.EntMan.SpawnAttachedTo(Mob, _coords);
                _spawnSys.EquipStartingGear(_entity, _gear);
                server.EntMan.DeleteEntity(_entity);
            }
        });
    }
}
