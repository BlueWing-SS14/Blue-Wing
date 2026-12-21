using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Chemistry;
using Content.Shared.Chemistry.Components;
//using Content.Shared.Prototypes; // Trauma - die
using Robust.Client.GameObjects;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests;

/// <summary>
/// Tests to see if any entity prototypes specify solution fill level sprites that don't exist.
/// </summary>
[TestFixture]
[Category("PrototypeTests")] // BW
public sealed class FillLevelSpriteTest : GameTest
{
    private static readonly string[] HandStateNames = ["left", "right"];
    private static readonly string[] EquipStateNames = ["back", "suitstorage"];

    [Test]
    public async Task FillLevelSpritesExist()
    {
        var pair = Pair;
        var client = pair.Client;
        // <Trauma> - microoptimisation
        var protoMan = CProtoMan;
        var entMan = CEntMan;
        var factory = entMan.ComponentFactory;
        var appearanceName = factory.CompName<AppearanceComponent>();
        var spriteName = factory.CompName<SpriteComponent>();
        var visualsName = factory.CompName<SolutionContainerVisualsComponent>();
        // </Trauma>
        var spriteSystem = client.System<SpriteSystem>();

        await client.WaitAssertion(() =>
        {
            // <Trauma> - optimise this shit
            /* remove protos here, no need to sort it or allocate a list at all
            var protos = protoMan.EnumeratePrototypes<EntityPrototype>()
                .Where(p => !p.Abstract)
                .Where(p => !pair.IsTestPrototype(p))
                .Where(p => p.TryComp<SolutionContainerVisualsComponent>(out _, componentFactory))
                .OrderBy(p => p.ID)
                .ToList();
            */

            Assert.Multiple(() =>
            {
                foreach (var proto in protoMan.EnumeratePrototypes<EntityPrototype>())
                {
                    // get relevant prototype data here
                    if (!proto.TryComp<SolutionContainerVisualsComponent>(visualsName, out var visuals) ||
                        pair.IsTestPrototype(proto))
                        continue;

                    // use CompNames from above
                    Assert.That(proto.HasComp(spriteName), $"{proto.ID} has no SpriteComponent."); // BW
                    if (!proto.HasComp(appearanceName))
                    {
                        Assert.Fail(@$"{proto.ID} has SolutionContainerVisualsComponent but no AppearanceComponent.");
                    }

                    // BW start: resources aren't preloaded, spawning the entity loads its RSIs
                    var hasFill = !string.IsNullOrEmpty(visuals.FillBaseName) && visuals.MaxFillLevels > 0;
                    var hasInHands = !string.IsNullOrEmpty(visuals.InHandsFillBaseName) && visuals.InHandsMaxFillLevels > 0;
                    var hasEquipped = !string.IsNullOrEmpty(visuals.EquippedFillBaseName) && visuals.EquippedMaxFillLevels > 0;
                    if (!hasFill && !hasInHands && !hasEquipped)
                        continue;

                    var entity = CSpawn(proto.ID);
                    var sprite = entMan.GetComponent<SpriteComponent>(entity);

                    // Test base sprite fills
                    if (hasFill)
                    {
                        if (!spriteSystem.LayerMapTryGet(entity, SolutionContainerLayers.Fill, out var fillLayerId, false) ||
                            !spriteSystem.TryGetLayer(entity, fillLayerId, out var fillLayer, false) ||
                            fillLayer.ActualRsi is not { } rsi)
                        {
                            Assert.Fail($"{proto.ID} has SolutionContainerVisualsComponent but no fill layer with an RSI.");
                            continue;
                        }
                        // BW end

                        for (var i = 1; i <= visuals.MaxFillLevels; i++)
                        {
                            var state = $"{visuals.FillBaseName}{i}";
                            Assert.That(rsi.TryGetState(state, out _), @$"{proto.ID} has SolutionContainerVisualsComponent with
                                MaxFillLevels = {visuals.MaxFillLevels}, but {rsi.Path} doesn't have state {state}!");
                        }
                    }

                    if ((hasInHands || hasEquipped) && sprite.BaseRSI == null) // BW
                    {
                        Assert.Fail($"{proto.ID} has no base RSI for its fill states.");
                        continue;
                    }

                    // Test inhand sprite fills
                    if (hasInHands)
                    {
                        var rsi = sprite.BaseRSI;
                        for (var i = 1; i <= visuals.InHandsMaxFillLevels; i++)
                        {
                            foreach (var handname in HandStateNames)
                            {
                                var state = $"inhand-{handname}{visuals.InHandsFillBaseName}{i}";
                                Assert.That(rsi.TryGetState(state, out _), @$"{proto.ID} has SolutionContainerVisualsComponent with
                                    InHandsMaxFillLevels = {visuals.InHandsMaxFillLevels}, but {rsi.Path} doesn't have state {state}!");
                            }
                        }
                    }

                    // Test equipped sprite fills
                    if (hasEquipped)
                    {
                        var rsi = sprite.BaseRSI;
                        for (var i = 1; i <= visuals.EquippedMaxFillLevels; i++)
                        {
                            foreach (var equipName in EquipStateNames)
                            {
                                var state = $"equipped-{equipName}{visuals.EquippedFillBaseName}{i}";
                                Assert.That(rsi.TryGetState(state, out _), @$"{proto.ID} has SolutionContainerVisualsComponent with
                                    EquippedMaxFillLevels = {visuals.EquippedMaxFillLevels}, but {rsi.Path} doesn't have state {state}!");
                            }
                        }
                    }
                }
            });
            // <Trauma>
        });
    }
}
