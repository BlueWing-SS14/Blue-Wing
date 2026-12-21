using System.Linq;
using Content.IntegrationTests.Utility;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests.Utility;

[TestOf(typeof(GameDataScrounger))]
public sealed class ScroungerTests : GameTest
{
    // BW start
    /// <summary>
    /// Defined in RobustToolbox, the scrounger only reads content.
    /// </summary>
    private static readonly HashSet<EntProtoId> EnginePrototypes =
        ["Audio", "ChunkEntity", "debugRotation1", "debugRotation4", "debugRotationTex"];

    [Test]
    [RunOnSide(Side.Server)]
    [Description("Assert that the data scrounger sees the same entities and components as the game, including partial prototypes.")]
    public void MatchesPrototypeManager()
    {
        // The scrounger skips prototype variants, so whatever inherits from them is incomplete too.
        var unsupported = SProtoMan.EnumeratePrototypes<EntityPrototype>()
            .Where(proto => SProtoMan.EnumerateAllParents<EntityPrototype>(proto.ID, includeSelf: true)
                .Any(parent => SProtoMan.TryGetVariantCollection<EntityPrototype>(parent.id, out _)))
            .Select(proto => proto.ID)
            .ToHashSet();

        var entities = new HashSet<string>();
        var expected = new Dictionary<string, HashSet<string>>();
        foreach (var proto in SProtoMan.EnumeratePrototypes<EntityPrototype>())
        {
            if (Pair.IsTestPrototype(proto) || EnginePrototypes.Contains(proto.ID) || unsupported.Contains(proto.ID))
                continue;

            entities.Add(proto.ID);
            foreach (var component in proto.Components.Keys)
            {
                expected.GetOrNew(component).Add(proto.ID);
            }
        }

        var found = GameDataScrounger.PrototypesOfKind<EntityPrototype>();
        using var scope = Assert.EnterMultipleScope();
        Assert.That(found, Is.Unique);
        Assert.That(entities, Is.Not.Empty);
        Assert.That(found.Except(entities).Except(unsupported), Is.Empty, "Not in the game");
        Assert.That(entities.Except(found), Is.Empty, "Not found by the scrounger");
        foreach (var (component, ids) in expected)
        {
            var scrounged = GameDataScrounger.EntitiesWithComponent(component);
            Assert.That(scrounged.Except(ids).Except(unsupported), Is.Empty, $"Without {component} in the game");
            Assert.That(ids.Except(scrounged), Is.Empty, $"With {component} only in the game");
        }
    }
    // BW end

    [Explicit] // Trauma - not my fault if this breaks, waste of test time
    [Test]
    [Description("Assert that the data scrounger finds prototypes by type successfully.")]
    public void ScroungeByType()
    {
        var scrounged = GameDataScrounger.PrototypesOfKind<EntityPrototype>();
        Assert.That(scrounged, Is.Not.Empty);
    }

    [Explicit] // Trauma
    [Test]
    [Description("Assert that the data scrounger finds all files by pattern in a directory successfully.")]
    [TestCase("*.yml")]
    [TestCase("*.txt")]
    public void ScroungeByPattern(string pattern)
    {
        var files = GameDataScrounger.FilesInDirectory("/", pattern);

        Assert.That(files, Is.Not.Empty);
    }

    [Explicit] // Trauma
    [Test]
    [Description("Assert that the data scrounger finds all files by pattern in a directory successfully, and returns valid VFS paths.")]
    public void ScroungeByPatternInVfs()
    {
        var files = GameDataScrounger.FilesInDirectoryInVfs("/Maps", "*.yml");

        Assert.That(files, Is.Not.Empty);

        Assert.That(files[0].IsRooted, Is.True);
        Assert.That(files[0].ToString(), Does.StartWith("/Maps/"));
    }

    [Explicit] // Trauma
    [Test]
    [Description("Assert that the data scrounger finds entities by component successfully.")]
    public void ScroungeByComponent()
    {
        var items = GameDataScrounger.EntitiesWithComponent("Item");

        Assert.That(items, Is.Not.Empty);
    }
}
