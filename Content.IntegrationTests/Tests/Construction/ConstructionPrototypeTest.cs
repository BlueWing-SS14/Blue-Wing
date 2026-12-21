using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Utility;
using Content.Server.Construction.Components;
using Content.Shared.Construction.Prototypes;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Construction
{
    [TestFixture]
    public sealed class ConstructionPrototypeTest : GameTest
    {
        // discount linter for construction graphs
        // TODO: Create serialization validators for these?
        // Top test definitely can be but writing a serializer takes ages.

        /// <summary>
        /// Checks every entity prototype with a construction component has a valid start node.
        /// </summary>
        [Test]
        [TestOf(typeof(ConstructionComponent))]
        [RunOnSide(Side.Server)]
        [Description("Tests that a given entity specifies a valid node for construction, and optionally a valid one for deconstruction.")]
        public void ConstructionComponentValid() // BW
        {
            var constructablePrototypes = GameDataScrounger.EntitiesWithComponent("Construction");

            using (Assert.EnterMultipleScope())
            {
                foreach (var protoKey in constructablePrototypes)
                {
                    var proto = SProtoMan.Index(protoKey);
                    var construction = (ConstructionComponent)proto.Components["Construction"].Component;

                    var graph = SProtoMan.Index(construction.Graph);

                    Assert.That(graph.Nodes.ContainsKey(construction.Node),
                        $"Found no node \"{construction.Node}\" on graph \"{graph.ID}\" for entity \"{proto.ID}\"!");

                    if (construction.DeconstructionNode is not { } target)
                        continue;

                    Assert.That(graph.Nodes.ContainsKey(target),
                        $"Invalid deconstruction node \"{target}\" on graph \"{graph.ID}\" for construction entity \"{proto.ID}\"!");
                }
            }
        }

        [Test]
        [TestOf(typeof(ConstructionPrototype))]
        [RunOnSide(Side.Server)]
        [Description("Tests that a given construction prototype has a valid starting and target node, and a valid path between them.")]
        public void ConstructionFormsValidGraph() // BW
        {
            var constructions = GameDataScrounger.PrototypesOfKind<ConstructionPrototype>();
            Assert.That(constructions, Is.Not.Empty);
            using var scope = Assert.EnterMultipleScope();
            foreach (var id in constructions)
            {
                var proto = SProtoMan.Index<ConstructionPrototype>(id);
                var start = proto.StartNode;
                var target = proto.TargetNode;
                var graph = SProtoMan.Index(proto.Graph);
                var context = $"{id} on graph {graph.ID} ({start} -> {target})";
                var hasStart = graph.Nodes.ContainsKey(start);
                var hasTarget = graph.Nodes.ContainsKey(target);
                Assert.That(hasStart, $"Missing start node for {context}");
                Assert.That(hasTarget, $"Missing target node for {context}");
                if (!hasStart || !hasTarget)
                    continue;

                if (!graph.TryPath(start, target, out var path) || path is not { Length: > 0 })
                {
                    Assert.Fail($"No valid path for {context}");
                    continue;
                }

                var next = path[0];
                var nextId = next.Entity.GetId(null, null, new(SEntMan));
                if (nextId == null || !SProtoMan.TryIndex(nextId, out EntityPrototype entity))
                {
                    Assert.Fail($"Invalid entity {nextId} [{next.Entity}] at node {next.Name} for {context}");
                    continue;
                }

                Assert.That(entity.Components.ContainsKey("Construction"),
                    $"Entity {entity.ID} at node {next.Name} has no ConstructionComponent for {context}");
            }
        }
    }
}
