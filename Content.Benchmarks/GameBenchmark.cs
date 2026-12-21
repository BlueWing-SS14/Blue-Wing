using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using Content.IntegrationTests;
using Content.IntegrationTests.Pair;
using Robust.Shared;

namespace Content.Benchmarks;

/// <summary>
/// Base class for benchmarks that need a running game.
/// </summary>
public abstract class GameBenchmark
{
    private readonly ContentPoolManager _pool = new();
    protected TestPair Pair { get; private set; } = default!;

    protected async Task StartGame(params Assembly[] modules)
    {
#if !DEBUG
        ProgramShared.PathOffset = "../../../../";
#endif
        _pool.StartupForTools(modules);
        Pair = await _pool.GetPair(testContext: new ExternalTestContext("Benchmark", TextWriter.Null));
    }

    /// <summary>
    /// The pair is killed because returning it to the pool throws if there are dummy sessions.
    /// </summary>
    [GlobalCleanup]
    public async Task Cleanup()
    {
        try
        {
            if (Pair != null)
                await Pair.KillAsync();
        }
        finally
        {
            _pool.Shutdown();
        }
    }
}
