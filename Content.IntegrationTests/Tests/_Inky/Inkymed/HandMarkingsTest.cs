using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Body;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Inky.Inkymed;

public sealed class HandMarkingsTest : GameTest
{
    /// <summary>
    /// makes sure that characters saved with separate hands and feet keep their markings on the arms and legs
    /// </summary>
    [Test]
    [TestCase("HandRight", "ArmRight", HumanoidVisualLayers.RHand, "MakeupNailPolishRight")]
    [TestCase("FootLeft", "LegLeft", HumanoidVisualLayers.LFoot, "FootDollJointsTattooLeft")]
    public async Task OldMarkingsMoveTest(string oldOrgan, string newOrgan, HumanoidVisualLayers layer, string marking)
    {
        await Server.WaitAssertion(() =>
        {
            var colors = new List<Color> { Color.Red };
            var saved = new HumanoidCharacterAppearance(Color.Black, Color.White, new()
            {
                [oldOrgan] = new() { [layer] = [new Marking(marking, colors)] },
            });

            var valid = HumanoidCharacterAppearance.EnsureValid(saved, "Human", Sex.Female);

            Assert.That(valid.Markings, Does.Not.ContainKey(new ProtoId<OrganCategoryPrototype>(oldOrgan)));
            Assert.That(valid.Markings[newOrgan].GetValueOrDefault(layer), Has.Count.EqualTo(1));
            Assert.That(valid.Markings[newOrgan][layer][0].MarkingId.ToString(), Is.EqualTo(marking));
        });
    }
}
