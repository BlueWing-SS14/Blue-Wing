using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Content.Client.Popups;
using Content.Server.Nutrition.EntitySystems;
using Content.Shared.Alert;
using Content.Shared.Atmos.Rotting;
using Content.Shared.Bed.Sleep;
using Content.Shared.Buckle;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.CombatMode;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Dataset;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Inventory;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Nutrition;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Silicons.Borgs.Components;
using Content.Shared.Smoking;
using Content.Shared.Stealth.Components;
using Content.Shared.Tag;
using Content.Trauma.Client._BW.Mood;
using Content.Trauma.Server._BW.Mood;
using Content.Trauma.Shared.Silicon.Components;
using Content.Trauma.Shared._BW.Mood;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._BW.Mood;

public sealed class MoodTest : GameTest
{
    private static readonly EntProtoId Human = "MobHuman";
    private static readonly EntProtoId Mouse = "MobMouse";
    private static readonly ProtoId<AlertPrototype> MoodAlert = "Mood";
    private static readonly ProtoId<DamageTypePrototype> Blunt = "Blunt";
    private static readonly ProtoId<TagPrototype> SiliconMob = "SiliconMob";
    private static readonly ProtoId<MoodEffectPrototype> Attacked = "MoodAttacked";
    private static readonly ProtoId<MoodEffectPrototype> Defeated = "MoodDefeated";
    private static readonly ProtoId<MoodEffectPrototype> Victorious = "MoodVictorious";
    private static readonly ProtoId<MoodEffectPrototype> WitnessedDeath = "MoodWitnessedDeath";
    private static readonly ProtoId<MoodEffectPrototype> Happiness = "MoodHappiness";

    private static readonly string[] Robots =
    [
        "MobIPC", "PlayerBorgGeneric", "PlayerBorgSyndicateAssaultBattery", "XenoborgEngi", "MobMedibot",
        "MobCleanBot", "MobHivebot", "PersonalAI", "PotatoAI", "MobAncientGuardBot",
        "PositronicBrain", "StationAiBrain",
    ];

    [SidedDependency(Side.Server)] private AlertsSystem _alerts = default!;
    [SidedDependency(Side.Server)] private DamageableSystem _damage = default!;
    [SidedDependency(Side.Server)] private MobStateSystem _mobState = default!;
    [SidedDependency(Side.Server)] private SatiationSystem _satiation = default!;
    [SidedDependency(Side.Server)] private ServerMoodSystem _mood = default!;
    [SidedDependency(Side.Server)] private SharedCombatModeSystem _combat = default!;
    [SidedDependency(Side.Server)] private SharedGodmodeSystem _godmode = default!;
    [SidedDependency(Side.Server)] private TagSystem _tag = default!;
    [SidedDependency(Side.Server)] private IngestionSystem _ingestion = default!;
    [SidedDependency(Side.Server)] private InventorySystem _inventory = default!;
    [SidedDependency(Side.Server)] private SharedBuckleSystem _buckle = default!;
    [SidedDependency(Side.Server)] private SharedHandsSystem _hands = default!;
    [SidedDependency(Side.Server)] private SharedInteractionSystem _interaction = default!;
    [SidedDependency(Side.Server)] private SharedSolutionContainerSystem _solution = default!;
    [SidedDependency(Side.Server)] private SleepingSystem _sleeping = default!;
    [SidedDependency(Side.Server)] private SmokingSystem _smoking = default!;

    [Test]
    public async Task RobotPrototypesAreImmune()
    {
        await Server.WaitAssertion(() =>
        {
            var factory = SEntMan.ComponentFactory;
            var failed = SProtoMan.EnumeratePrototypes<EntityPrototype>()
                .Where(x => !x.Abstract && IsRobot(x) && !x.HasComp<MoodImmuneComponent>(factory))
                .Select(x => x.ID)
                .ToList();

            TestContext.Out.WriteLine(string.Join('\n', failed));
            Assert.That(failed, Is.Empty, "Robots must have MoodImmune");

            bool IsRobot(EntityPrototype proto)
            {
                return proto.HasComp<BorgChassisComponent>(factory) ||
                       proto.HasComp<SiliconComponent>(factory) ||
                       proto.HasComp<BorgBrainComponent>(factory) && proto.HasComp<MobStateComponent>(factory) ||
                       proto.TryGetComponent<TagComponent>(out var tag, factory) && _tag.HasTag(tag, SiliconMob);
            }
        });
    }

    [Test]
    public async Task RobotsHaveNoMood()
    {
        var map = await Pair.CreateTestMap();
        var failed = new List<string>();
        await Server.WaitPost(() =>
        {
            foreach (var id in Robots)
            {
                var robot = SSpawnAtPosition(id, map.GridCoords);
                Server.PlayerMan.SetAttachedEntity(ServerSession!, robot);
                if (SHasComp<MoodComponent>(robot))
                    failed.Add(id);
            }

            Server.PlayerMan.SetAttachedEntity(ServerSession!, null);
        });

        TestContext.Out.WriteLine(string.Join('\n', failed));
        Assert.That(failed, Is.Empty, "Robots must not have a mood");
    }

    [Test]
    public async Task ConditionsChangeMood()
    {
        var map = await Pair.CreateTestMap();
        var mob = EntityUid.Invalid;
        await Server.WaitAssertion(() =>
        {
            var mouse = SSpawnAtPosition(Mouse, map.GridCoords);
            Server.PlayerMan.SetAttachedEntity(ServerSession!, mouse);
            Assert.That(SHasComp<MoodComponent>(mouse), "Mouse has no mood");

            mob = SSpawnAtPosition(Human, map.GridCoords);
            Server.PlayerMan.SetAttachedEntity(ServerSession!, mob);
            var mood = SEntity<MoodComponent>(mob);
            Assert.That(mood.Comp.Level, Is.EqualTo(MoodSystem.NeutralLevel));
            Assert.That(_alerts.IsShowingAlert(mob, MoodAlert), "Mood alert is not shown");

            var satiation = SEntity<SatiationComponent>(mob);
            _satiation.SetValue(satiation, SatiationSystem.Hunger, 0f);
            _satiation.SetValue(satiation, SatiationSystem.Thirst, 0f);
            _mood.Refresh(mood);
            Assert.That(mood.Comp.Conditions, Has.Count.EqualTo(2));
            Assert.That(mood.Comp.Level, Is.EqualTo(MoodSystem.NeutralLevel), "Hunger and thirst alone ruined the mood");

            _satiation.SetValue(satiation, SatiationSystem.Hunger, 150f);
            _satiation.SetValue(satiation, SatiationSystem.Thirst, 450f);
            Hurt(mob, 80);
            _mood.Refresh(mood);
            Assert.That(mood.Comp.Level, Is.EqualTo(MoodSystem.BadLevel), "Heavy wounds did not ruin the mood");
            Assert.That(mood.Comp.Effects, Is.Empty, "Damage without an attacker counted as a fight");
        });

        await Pair.RunTicksSync(10);
        await Client.WaitAssertion(() =>
        {
            Assert.That(CComp<MoodComponent>(ToClientUid(mob)).Level, Is.EqualTo(MoodSystem.BadLevel));
        });

        await Server.WaitAssertion(() =>
        {
            var mood = SEntity<MoodComponent>(mob);
            _mood.AddEffect(mob, Happiness);
            _mood.Refresh(mood);
            Assert.That(mood.Comp.Level, Is.GreaterThan(MoodSystem.BadLevel));

            _mobState.ChangeMobState(mob, MobState.Dead);
            _mood.Refresh(mood);
            Assert.That(_alerts.IsShowingAlert(mob, MoodAlert), Is.False, "The dead have a mood");
        });
    }

    [Test]
    public async Task FightsChangeMood()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var victim = SSpawnAtPosition(Human, map.GridCoords);
            var attacker = SSpawnAtPosition(Human, map.GridCoords);
            var witness = SSpawnAtPosition(Human, map.GridCoords);
            foreach (var mob in new[] { victim, attacker, witness })
            {
                Server.PlayerMan.SetAttachedEntity(ServerSession!, mob);
            }

            Hurt(victim, 10, attacker);
            Assert.That(SComp<MoodComponent>(victim).Effects, Is.Empty, "Harm outside of combat mode counted as a fight");

            _combat.SetInCombatMode(attacker, true);
            Hurt(victim, 10, attacker);
            Assert.That(SComp<MoodComponent>(victim).Effects.Keys, Is.EquivalentTo(new[] { Attacked }));
            Assert.That(SComp<MoodComponent>(attacker).Effects, Is.Empty);

            var passive = SSpawnAtPosition(Human, map.GridCoords);
            SEntMan.EnsureComponent<MoodComponent>(passive);
            Hurt(passive, 110, attacker);
            Assert.That(_mobState.IsAlive(passive), Is.False);
            Assert.That(HasEffect(attacker, "MoodVictorious"), Is.False);

            _combat.SetInCombatMode(victim, true);
            Hurt(victim, 110, attacker);
            Assert.That(_mobState.IsAlive(victim), Is.False);
            Assert.That(SComp<MoodComponent>(victim).Effects.Keys, Is.EquivalentTo(new[] { Attacked, Defeated }));
            Assert.That(SComp<MoodComponent>(attacker).Effects.Keys, Is.EquivalentTo(new[] { Victorious }));
            Assert.That(SComp<MoodComponent>(witness).Effects, Is.Empty);

            _mobState.ChangeMobState(victim, MobState.Dead, origin: attacker);
            Assert.That(SComp<MoodComponent>(witness).Effects.Keys, Is.EquivalentTo(new[] { WitnessedDeath }));
            Assert.That(SComp<MoodComponent>(attacker).Effects.Keys, Is.EquivalentTo(new[] { Victorious }));
        });
    }

    [Test]
    public async Task ThoughtsAreAboutVisiblePeople()
    {
        var map = await Pair.CreateTestMap();
        var player = EntityUid.Invalid;
        var other = EntityUid.Invalid;
        await Server.WaitPost(() =>
        {
            player = SSpawnAtPosition(Human, map.GridCoords);
            other = SSpawnAtPosition(Human, map.GridCoords);
            Server.PlayerMan.SetAttachedEntity(ServerSession!, player);
        });
        await Pair.RunTicksSync(15);

        await Client.WaitAssertion(() =>
        {
            var mood = CEntMan.System<ClientMoodSystem>();
            var viewer = ToClientUid(player);
            var target = ToClientUid(other);
            Assert.That(mood.CanSee(viewer, target));

            var name = CEntMan.GetComponent<MetaDataComponent>(target).EntityName;
            var thoughts = Enumerable.Range(0, 300).Select(_ => mood.GetThought(viewer, MoodSystem.WorstLevel)).ToList();
            Assert.That(thoughts, Has.None.Contains("mood-thought"));
            Assert.That(thoughts, Has.Some.Contains(name));
            TestContext.Out.WriteLine(string.Join('\n', thoughts.Distinct()));
        });

        await Server.WaitPost(() => SEntMan.EnsureComponent<StealthComponent>(other));
        await Pair.RunTicksSync(15);

        await Client.WaitAssertion(() =>
        {
            var mood = CEntMan.System<ClientMoodSystem>();
            Assert.That(mood.CanSee(ToClientUid(player), ToClientUid(other)), Is.False, "Thoughts reveal stealthed people");
        });
    }

    [Test]
    public async Task BadMoodShowsThoughts()
    {
        var map = await Pair.CreateTestMap();
        var player = EntityUid.Invalid;
        var other = EntityUid.Invalid;
        await Server.WaitPost(() =>
        {
            player = SSpawnAtPosition(Human, map.GridCoords);
            other = SSpawnAtPosition(Human, map.GridCoords);
            _godmode.EnableGodmode(player);
            Server.PlayerMan.SetAttachedEntity(ServerSession!, player);
        });

        var thoughts = new List<string>();
        for (var i = 0; i < 750 && thoughts.Count == 0; i++)
        {
            await Server.WaitPost(() =>
            {
                _mood.AddEffect(player, Defeated);
                _mood.AddEffect(player, WitnessedDeath);
            });
            await RunSeconds(0.2f);
            await Client.WaitPost(() => thoughts.AddRange(CEntMan.System<PopupSystem>().WorldLabels
                .Select(x => x.Text)
                .Where(x => x.StartsWith('«'))));
        }

        TestContext.Out.WriteLine(string.Join('\n', thoughts));
        Assert.That(thoughts, Is.Not.Empty, "No thoughts were shown in a bad mood");
    }

    [Test]
    public async Task MoodTextExplainsMood()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var mob = SSpawnAtPosition(Human, map.GridCoords);
            Server.PlayerMan.SetAttachedEntity(ServerSession!, mob);
            var mood = SEntity<MoodComponent>(mob);
            Assert.That(GetText(), Is.EqualTo("Настроение обычное. Ничего особенного не происходит."));

            _mood.AddEffect(mob, WitnessedDeath);
            Assert.That(GetText(), Is.EqualTo("Настроение так себе. На моих глазах кто-то умер."));

            Hurt(mob, 50);
            Assert.That(GetText(), Is.EqualTo("Настроение плохое. Раны болят, трудно думать о чём-то ещё. На моих глазах кто-то умер."));

            _mood.AddEffect(mob, Happiness);
            _mood.AddEffect(mob, Victorious);
            Assert.That(GetText(), Does.StartWith("Настроение хорошее. Счастье переполняет меня."));

            string GetText()
            {
                _mood.Refresh(mood);
                var text = FormattedMessage.RemoveMarkupPermissive(_mood.GetMoodText(mood.Comp));
                TestContext.Out.WriteLine(text);
                return text;
            }
        });
    }

    [Test]
    public async Task FoodChangesMood()
    {
        var map = await Pair.CreateTestMap();
        var failed = new List<string>();
        await Server.WaitPost(() =>
        {
            Eat("FoodBurgerCheese", "MoodTastyMeal");
            Eat("FoodCakeChocolateSlice", "MoodTastyMeal");
            Eat("FoodSoupBeet", "MoodTastyMeal");
            Eat("FoodSnackChips", "MoodTastySnack");
            Eat("FoodBadRecipe", "MoodAwfulFood");
            Eat("FoodBreadMoldySlice", "MoodAwfulFood");
            Eat("FoodNutrientPaste", "MoodNutrientPaste");
            Eat("FoodSnackNutribrickOpen", "MoodNutrientPaste");
            Eat("FoodSnackSynthSausage", "MoodSynthMeat");
            Eat("FoodMeatSynthCooked", "MoodSynthMeat");
            Eat("FoodMeatSynthCutletCooked", "MoodSynthMeat");
            Eat("FoodMeatCooked", "MoodRealMeat");
            Eat("FoodMeatCutletCooked", "MoodRealMeat");
            Eat("FoodTinMRE", "MoodRealMeat");
            Eat("FoodDough", "");
            Eat("DrinkBeerBottleFull", "MoodTastyDrink");
            Eat("DrinkCoffee", "MoodTastyDrink");
            Eat("DrinkWaterBottleFull", "");
            Eat("FoodBurgerCheese", "MoodAwfulFood", true);

            void Eat(string id, string expected, bool rotten = false)
            {
                var mob = SSpawnAtPosition(Human, map.GridCoords);
                Server.PlayerMan.SetAttachedEntity(ServerSession!, mob);
                var food = SSpawnAtPosition(id, map.GridCoords);
                if (rotten)
                    SEntMan.EnsureComponent<RottingComponent>(food);

                if (!_solution.TryGetSolution(food, SComp<EdibleComponent>(food).Solution, out _, out var solution) ||
                    solution.Volume == 0)
                {
                    failed.Add($"{id} is empty");
                    return;
                }

                var ev = new IngestingEvent(food, solution.Clone(), false);
                SEntMan.EventBus.RaiseLocalEvent(mob, ref ev);
                var actual = string.Join(", ", SComp<MoodComponent>(mob).Effects.Keys.Select(x => x.Id));
                if (actual != expected)
                    failed.Add($"{id}: expected '{expected}', got '{actual}'");
            }
        });

        Assert.That(failed, Is.Empty, string.Join('\n', failed));
    }

    [Test]
    public async Task TraceAmountsDoNotMakeWaterTasty()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var mob = SSpawnAtPosition(Human, map.GridCoords);
            SEntMan.EnsureComponent<MoodComponent>(mob);
            var drink = SSpawnAtPosition("DrinkWaterBottleFull", map.GridCoords);
            const string water = "Water";
            const string beer = "Beer";
            var sip = new Solution(water, 99);
            sip.AddReagent(beer, 1);
            var ev = new IngestingEvent(drink, sip, false);
            SEntMan.EventBus.RaiseLocalEvent(mob, ref ev);
            Assert.That(HasEffect(mob, "MoodTastyDrink"), Is.False);
        });
    }

    [Test]
    public async Task EatingRaisesMood()
    {
        var map = await Pair.CreateTestMap();
        var mob = EntityUid.Invalid;
        await Server.WaitAssertion(() =>
        {
            mob = SSpawnAtPosition(Human, map.GridCoords);
            _godmode.EnableGodmode(mob);
            Server.PlayerMan.SetAttachedEntity(ServerSession!, mob);
            var burger = SSpawnAtPosition("FoodBurgerCheese", map.GridCoords);
            Assert.That(_hands.TryPickupAnyHand(mob, burger));
            Assert.That(_ingestion.TryIngest(mob, burger));
        });
        await RunSeconds(4);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SComp<MoodComponent>(mob).Effects.Keys.Select(x => x.Id), Does.Contain("MoodTastyMeal"));
        });
    }

    [Test]
    public async Task RestRaisesMood()
    {
        var map = await Pair.CreateTestMap();
        var mob = EntityUid.Invalid;
        var floor = EntityUid.Invalid;
        await Server.WaitAssertion(() =>
        {
            floor = SSpawnAtPosition(Human, map.GridCoords);
            mob = SSpawnAtPosition(Human, map.GridCoords);
            foreach (var uid in new[] { floor, mob })
            {
                _godmode.EnableGodmode(uid);
                Server.PlayerMan.SetAttachedEntity(ServerSession!, uid);
            }
        });
        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            var bed = SSpawnAtPosition("Bed", map.GridCoords);
            Assert.That(_buckle.TryBuckle(mob, mob, bed));
            Assert.That(_sleeping.TrySleeping(mob));
            Assert.That(_sleeping.TrySleeping(floor));
        });
        await RunSeconds(62);
        await Server.WaitAssertion(() =>
        {
            Assert.That(_sleeping.TryWaking(mob, true));
            var secondBed = SSpawnAtPosition("Bed", map.GridCoords);
            Assert.That(_buckle.TryBuckle(floor, mob, secondBed));
            Assert.That(_sleeping.TryWaking(floor, true));
            Assert.That(HasEffect(mob, "MoodRested"), "Sleeping in a bed gave nothing");
            Assert.That(HasEffect(floor, "MoodRested"), Is.False, "Sleeping on the floor counted as rest");

            Assert.That(_sleeping.TrySleeping(floor));
            Assert.That(_sleeping.TryWaking(floor, true));
        });
    }

    [Test]
    public async Task ComfortsRaiseMood()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var patient = SSpawnAtPosition(Human, map.GridCoords);
            Server.PlayerMan.SetAttachedEntity(ServerSession!, patient);
            var medic = SSpawnAtPosition(Human, map.GridCoords);
            Server.PlayerMan.SetAttachedEntity(ServerSession!, medic);
            var mood = SEntity<MoodComponent>(medic);

            var plushie = SSpawnAtPosition("PlushieLizard", map.GridCoords);
            Assert.That(_hands.TryPickupAnyHand(medic, plushie));
            Assert.That(_interaction.UseInHandInteraction(medic, plushie));
            Assert.That(HasEffect(medic, "MoodPlushie"), "Plushies give nothing");

            var cigarette = SSpawnAtPosition("Cigarette", map.GridCoords);
            Assert.That(_inventory.TryEquip(medic, cigarette, "mask", force: true));
            _mood.Refresh(mood);
            Assert.That(mood.Comp.Conditions.Select(x => x.Id), Does.Not.Contain("MoodSmoking"));
            _smoking.SetSmokableState(cigarette, SmokableState.Lit);
            _mood.Refresh(mood);
            Assert.That(mood.Comp.Conditions.Select(x => x.Id), Does.Contain("MoodSmoking"));

            _mobState.ChangeMobState(patient, MobState.Dead);
            _mobState.ChangeMobState(patient, MobState.Critical, origin: medic);
            Assert.That(HasEffect(medic, "MoodSavedLife"), "Saving a life gave nothing");
            Assert.That(HasEffect(patient, "MoodRevived"), "Being revived gave nothing");
        });
    }

    [Test]
    public async Task BarEveningGivesGoodMood()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var mob = SSpawnAtPosition(Human, map.GridCoords);
            Server.PlayerMan.SetAttachedEntity(ServerSession!, mob);
            foreach (var effect in new[] { "MoodTastyMeal", "MoodTastyDrink", "MoodMusic" })
            {
                _mood.AddEffect(mob, effect);
            }

            _mood.Refresh(SEntity<MoodComponent>(mob));
            Assert.That(SComp<MoodComponent>(mob).Level, Is.EqualTo(MoodSystem.GoodLevel));
        });
    }

    [Test]
    public async Task EverythingIsLocalized()
    {
        await Server.WaitAssertion(() =>
        {
            var loc = Server.ResolveDependency<ILocalizationManager>();
            var original = loc.DefaultCulture!;
            var mob = SSpawn(Human);
            var ids = SProtoMan.EnumeratePrototypes<MoodEffectPrototype>().Select(x => x.Description.Id)
                .Concat(Enumerable.Range(MoodSystem.WorstLevel, MoodSystem.BestLevel).Select(x => $"mood-level-{x}"))
                .Concat(SProtoMan.EnumeratePrototypes<LocalizedDatasetPrototype>()
                    .Where(x => x.ID.StartsWith("MoodThoughts"))
                    .SelectMany(x => x.Values))
                .ToList();

            Assert.Multiple(() =>
            {
                foreach (var culture in new[] { "ru-RU", "en-US" })
                {
                    loc.SetCulture(new CultureInfo(culture));
                    foreach (var id in ids)
                    {
                        Assert.That(loc.TryGetString(id, out var text, ("target", mob)), $"{culture}: {id}");
                        TestContext.Out.WriteLine($"{culture}: {text}");
                    }

                    var effect = new AddMoodEffect { Effect = Happiness };
                    TestContext.Out.WriteLine(effect.EntityEffectGuidebookText(SProtoMan, SEntMan.EntitySysManager));
                }
            });

            loc.SetCulture(original);
        });
    }

    private bool HasEffect(EntityUid uid, string effect)
    {
        return SComp<MoodComponent>(uid).Effects.Keys.Any(x => x.Id == effect);
    }

    private void Hurt(EntityUid uid, int amount, EntityUid? origin = null)
    {
        var damage = new DamageSpecifier { DamageDict = new() { { Blunt, amount } } };
        _damage.ChangeDamage(uid, damage, ignoreResistances: true, origin: origin);
    }
}
