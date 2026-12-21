using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Utility;
using Content.Shared.Labels.Components;

namespace Content.IntegrationTests.Tests.Labels;

public sealed class LabelPrototypeTest : GameTest
{
    [Test]
    [TestOf(typeof(LabelComponent))]
    [RunOnSide(Side.Server)]
    [Description("Ensures entity prototypes do not set LabelComponent.CurrentLabel directly.")]
    public void CurrentLabelNotSetInPrototype() // BW
    {
        var labels = GameDataScrounger.EntitiesWithComponent("Label");
        Assert.That(labels, Is.Not.Empty);
        using var scope = Assert.EnterMultipleScope();
        foreach (var id in labels)
        {
            var proto = SProtoMan.Index(id);
            var comp = (LabelComponent)proto.Components["Label"].Component;
            Assert.That(comp.CurrentLabel, Is.Null.Or.Empty,
                $"Prototype {id} sets LabelComponent.CurrentLabel directly. Use LabelComponent.LocalizedLabel instead.");
        }
    }
}
