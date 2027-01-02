using System;
using System.Linq;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Body;
using Content.Shared.Charges.Systems;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Lathe.Prototypes;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Preferences.Loadouts.Effects;
using Content.Trauma.Shared._BW.Felinid;
using Content.Trauma.Shared.Knowledge.Components;
using Content.Goobstation.Shared.Enchanting.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._BW.Felinid;

public sealed class FelinidTest : GameTest
{
    private static readonly EntProtoId Felinid = "MobFelinid";
    private static readonly EntProtoId Mouse = "MobMouse";
    private static readonly EntProtoId BabelCurse = "CurseBabel";
    private static readonly EntProtoId Knowledge = "LanguageNekomimetic";
    private static readonly ProtoId<SpeciesPrototype> Species = "Felinid";
    private static readonly ProtoId<MarkingsGroupPrototype> Group = "Felinid";
    private static readonly ProtoId<LoadoutEffectGroupPrototype> Oxygen = "OxygenBreather";
    private static readonly ProtoId<LatheRecipePackPrototype> Translators = "Translators";

    [Test]
    public async Task BodyHasEarsAndTail()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var uid = SEntMan.SpawnEntity(Felinid, map.GridCoords);
            var organs = SEntMan.EntityQuery<OrganComponent, VisualOrganMarkingsComponent>(true)
                .Where(o => o.Item1.Body == uid && o.Item2.MarkingData.Group == Group)
                .ToDictionary(o => o.Item1.Category!.Value.Id, o => o.Item2);

            Assert.Multiple(() =>
            {
                Assert.That(organs.Keys, Is.EquivalentTo(new[] { "Ears", "Tail" }));
                Assert.That(organs["Ears"].MarkingData.Layers, Is.EquivalentTo(new[] { HumanoidVisualLayers.HeadTop }));
                Assert.That(organs["Tail"].MarkingData.Layers, Is.EquivalentTo(new[] { HumanoidVisualLayers.Tail }));
                Assert.That(SEntMan.EntityQuery<OrganComponent, VisualOrganMarkingsComponent>(true)
                        .Count(o => o.Item1.Body == uid && o.Item2.MarkingData.Layers.Contains(HumanoidVisualLayers.HeadTop)),
                    Is.EqualTo(1), "only the ears may take HeadTop markings");
            });
        });
    }

    [Test]
    public async Task DefaultAppearanceHasMarkings()
    {
        await Server.WaitAssertion(() =>
        {
            var appearance = HumanoidCharacterAppearance.DefaultWithSpecies(Species, Sex.Female);
            Assert.Multiple(() =>
            {
                Assert.That(appearance.Markings["Ears"][HumanoidVisualLayers.HeadTop], Has.Count.EqualTo(1));
                Assert.That(appearance.Markings["Tail"][HumanoidVisualLayers.Tail], Has.Count.EqualTo(1));
            });
        });
    }

    [Test]
    public async Task HookedUpInPrototypes()
    {
        await Server.WaitAssertion(() =>
        {
            var effects = SProtoMan.Index(Oxygen).Effects;
            Assert.Multiple(() =>
            {
                Assert.That(SProtoMan.Index(Species).RoundStart);
                Assert.That(effects, Has.Count.EqualTo(1));
                Assert.That(((SpeciesLoadoutEffect) effects[0]).Species, Does.Contain(Species));
                Assert.That(SProtoMan.Index(Translators).Recipes.Select(r => r.Id), Does.Contain("NekomimeticTranslator"));

                Assert.That(SProtoMan.Index(BabelCurse).TryComp(out ComponentsEnchantComponent curse, SEntMan.ComponentFactory));
                Assert.That(curse!.Added, Has.Count.EqualTo(1));
                var grant = (KnowledgeGrantOnWearComponent) curse.Added!.Values.Single().Component;
                Assert.That(grant.Skills.Keys.Select(k => k.Id), Does.Contain(Knowledge.Id));
                Assert.That(grant.Skills, Has.Count.GreaterThan(1));
            });
        });
    }

    [Test]
    public async Task MarkingsAreLocalized()
    {
        await Server.WaitAssertion(() =>
        {
            var loc = Server.ResolveDependency<ILocalizationManager>();
            Assert.Multiple(() =>
            {
                foreach (var marking in SProtoMan.EnumeratePrototypes<MarkingPrototype>())
                {
                    if (marking.GroupWhitelist?.Contains(Group) != true)
                        continue;

                    Assert.That(loc.HasString($"marking-{marking.ID}"), marking.ID);
                    foreach (var sprite in marking.Sprites.OfType<SpriteSpecifier.Rsi>())
                    {
                        Assert.That(loc.HasString($"marking-{marking.ID}-{sprite.RsiState}"), $"{marking.ID} {sprite.RsiState}");
                    }
                }
            });
        });
    }

    [Test]
    public async Task HairballAndMouse()
    {
        var actions = SEntMan.System<SharedActionsSystem>();
        var charges = SEntMan.System<SharedChargesSystem>();
        var hands = SEntMan.System<SharedHandsSystem>();
        var satiation = SEntMan.System<SatiationSystem>();
        var map = await Pair.CreateTestMap();

        EntityUid felinid = default;
        EntityUid mouse = default;
        EntityUid hairball = default;
        var hunger = 0f;

        await Server.WaitAssertion(() =>
        {
            felinid = SEntMan.SpawnEntity(Felinid, map.GridCoords);
            hairball = SEntMan.GetComponent<FelinidHairballComponent>(felinid).ActionEntity!.Value;
            Assert.That(charges.GetCurrentCharges(hairball), Is.EqualTo(1));

            actions.PerformAction(felinid, (hairball, SEntMan.GetComponent<ActionComponent>(hairball)), predicted: false);
            Assert.That(SEntMan.HasComponent<CoughingUpHairballComponent>(felinid));
            Assert.That(charges.GetCurrentCharges(hairball), Is.Zero);
        });

        await Pair.RunSeconds(3);

        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.HasComponent<CoughingUpHairballComponent>(felinid), Is.False);
            Assert.That(SEntMan.Count<HairballComponent>(), Is.EqualTo(1));

            var comp = SEntMan.GetComponent<SatiationComponent>(felinid);
            satiation.SetValue((felinid, comp), SatiationSystem.Hunger, 60f);
            hunger = satiation.GetValueOrNull((felinid, comp), SatiationSystem.Hunger)!.Value;

            mouse = SEntMan.SpawnEntity(Mouse, map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(felinid, mouse, checkActionBlocker: false));
            var eat = SEntMan.GetComponent<FelinidFoodComponent>(mouse).ActionEntity;
            Assert.That(eat, Is.Not.Null);
            actions.PerformAction(felinid, (eat!.Value, SEntMan.GetComponent<ActionComponent>(eat.Value)), predicted: false);
        });

        await Pair.RunTicksSync(5);

        await Server.WaitAssertion(() =>
        {
            var comp = SEntMan.GetComponent<SatiationComponent>(felinid);
            Assert.Multiple(() =>
            {
                Assert.That(SEntMan.Deleted(mouse));
                Assert.That(charges.GetCurrentCharges(hairball), Is.EqualTo(1));
                Assert.That(satiation.GetValueOrNull((felinid, comp), SatiationSystem.Hunger), Is.GreaterThan(hunger + 40f));
            });
        });
    }
}
