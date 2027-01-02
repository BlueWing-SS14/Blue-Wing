using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._BW.Economy;
using Content.Server.Cargo.Systems;
using Content.Server.Kitchen.Components;
using Content.Server.Kitchen.EntitySystems;
using Content.Server.Power.Components;
using Content.Shared._BW.Economy;
using Content.Shared.EntityTable;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Kitchen.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.VendingMachines;
using Content.Shared.VendingMachines.Components;
using Content.Trauma.Shared._BW.Mood;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._BW.Economy;

[TestFixture]
public sealed class FoodEconomyTest : GameTest
{
    private const string Paste = "FoodNutrientPaste";
    private const string Water = "DrinkWaterBottleFull";
    private const string Tin = "FoodTinMRE";
    private const int SurvivalPrice = 5;

    private static readonly ProtoId<VendingMachineInventoryPrototype> ChefInventory = "ChefvendInventory";
    private static readonly ProtoId<EntityTablePrototype> ChefCloset = "FillClosetChef";

    // Everything a random snack or drink spawner on a station can turn into.
    private static readonly string[] FoodMachines =
    [
        "VendingMachineSweetToof", "VendingMachineSustenance", "VendingMachineHotfood", "VendingMachineFitness",
        "VendingMachineWeeb", "VendingMachineDiscount", "VendingMachineSnack", "VendingMachineChang",
        "VendingMachineDonut", "VendingMachineSolsnack",
    ];

    private static readonly string[] DrinkMachines =
    [
        "VendingMachineCola", "VendingMachineDrGibb", "VendingMachinePwrGame", "VendingMachineShamblersJuice",
        "VendingMachineSmite", "VendingMachineSoda", "VendingMachineSovietSoda", "VendingMachineSpaceUp",
        "VendingMachineStarkist",
    ];

    [Test]
    public async Task SurvivalIsCheapEverywhere()
    {
        await Server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                foreach (var machine in FoodMachines)
                {
                    Check(machine, Paste);
                }

                foreach (var machine in DrinkMachines)
                {
                    Check(machine, Water);
                }
            });

            void Check(string id, string item)
            {
                Assert.That(SProtoMan.Index<EntityPrototype>(id).TryComp<VendingMachineComponent>(out var machine, SEntMan.ComponentFactory), Is.True, id);
                var pack = machine!.PackPrototypeId;
                Assert.That(SProtoMan.Index<VendingMachineInventoryPrototype>(pack).StartingInventory.GetValueOrDefault(item), Is.GreaterThan(0), $"{id} does not sell {item}");

                if (SProtoMan.TryIndex<VendingPricesPrototype>(pack.Id, out var prices))
                    Assert.That(prices.Prices.GetValueOrDefault(item, prices.Default), Is.EqualTo(SurvivalPrice), $"{item} in {id}");
            }
        });
    }

    [Test]
    [TestCase(Paste)]
    [TestCase("FoodSnackSynthSausage")]
    [TestCase("FoodMeatSynth")]
    public async Task CargoDoesNotBuySyntheticFood(string id)
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var pricing = Server.System<PricingSystem>();
            Assert.That(pricing.GetPrice(SSpawnAtPosition(id, map.GridCoords)), Is.Zero);
            Assert.That(pricing.GetEstimatedPrice(SProtoMan.Index<EntityPrototype>(id)), Is.Zero);
        });
    }

    [Test]
    public async Task EverySpeciesCanEatPaste()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var ingestion = Server.System<IngestionSystem>();
            var nutribrick = SSpawnAtPosition("FoodSnackNutribrickOpen", map.GridCoords);
            var paste = SSpawnAtPosition(Paste, map.GridCoords);

            Assert.Multiple(() =>
            {
                foreach (var species in SProtoMan.EnumeratePrototypes<SpeciesPrototype>())
                {
                    if (!species.RoundStart)
                        continue;

                    var mob = SSpawnAtPosition(species.Prototype, map.GridCoords);
                    var eatsFood = ingestion.CanIngest(mob, nutribrick);
                    Assert.That(ingestion.CanIngest(mob, paste) || !eatsFood && species.ID != "Moth", Is.True, $"{species.ID} can't eat the paste");
                    SDeleteNow(mob);
                }
            });
        });
    }

    [Test]
    public async Task ChefGetsNoRealMeat()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var stock = SProtoMan.Index(ChefInventory).StartingInventory;
            Assert.That(stock.Keys.Select(x => x.Id), Does.Not.Contain("FoodMeat"));
            Assert.That(stock.Keys.Select(x => x.Id), Does.Not.Contain("VariantCubeBox"));
            Assert.That(stock.Keys.Select(x => x.Id), Does.Contain("FoodMeatSynth"));

            var closet = Server.System<EntityTableSystem>().GetSpawns(SProtoMan.Index(ChefCloset)).Select(x => x.Id).ToArray();
            Assert.That(closet, Does.Not.Contain("VariantCubeBox"));
            Assert.That(closet, Does.Contain("FoodBoxCloth"));

            SSpawnAtPosition("SpawnIngredientsMeat", map.GridCoords);
        });
        await RunSeconds(10);
        await Server.WaitAssertion(() =>
        {
            Assert.That(CountOnMap("FoodMeatSynth"), Is.EqualTo(10));
            Assert.That(CountOnMap("FoodMeat") + CountOnMap("FoodMeatHuman"), Is.Zero);
        });
    }

    [Test]
    [TestCase("FoodMeat", "MoodRealMeat")]
    [TestCase("FoodMeatSynth", "MoodSynthMeat")]
    [TestCase("FoodSynthMeat", "MoodSynthMeat")]
    public async Task BurgerRemembersItsMeat(string meat, string expected)
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var microwave = SSpawnAtPosition("KitchenMicrowave", map.GridCoords);
            SEntMan.GetComponent<ApcPowerReceiverComponent>(microwave).NeedsPower = false;
            SEntMan.GetComponent<ApcPowerReceiverComponent>(microwave).Powered = true;
            var comp = SEntMan.GetComponent<MicrowaveComponent>(microwave);

            foreach (var id in new[] { "FoodBreadBun", "FoodCheeseSlice", meat })
            {
                Assert.That(Server.System<SharedContainerSystem>().Insert(SSpawnAtPosition(id, map.GridCoords), comp.Storage), Is.True, id);
            }

            comp.CurrentCookTimerTime = 10;
            Server.System<MicrowaveSystem>().Wzhzhzh(microwave, comp, null);
        });
        await RunSeconds(15);

        await Server.WaitAssertion(() =>
        {
            Assert.That(CountOnMap(meat), Is.Zero);
            var burger = SEntMan.AllEntities<MoodItemComponent>().Single(x => SEntMan.GetComponent<MetaDataComponent>(x).EntityPrototype?.ID == "FoodBurgerCheese");
            Assert.That(burger.Comp.Eaten?.Id, Is.EqualTo(expected));
        });
    }

    [Test]
    public async Task RealMeatIsSoldOnlyOnHolidays([Values] bool feast)
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var system = Server.System<FeastSystem>();
            Assert.That(system.Feast, Is.False);
            system.Feast = feast;

            try
            {
                var snacks = SSpawnAtPosition("VendingMachineSnack", map.GridCoords);
                var kitchen = SSpawnAtPosition("VendingMachineChefvend", map.GridCoords);
                Assert.That(SEntMan.GetComponent<VendingMachineComponent>(snacks).Inventory.ContainsKey(Tin), Is.EqualTo(feast));
                Assert.That(SEntMan.GetComponent<VendingMachineComponent>(kitchen).Inventory.ContainsKey("FoodMeat"), Is.EqualTo(feast));
            }
            finally
            {
                system.Feast = false;
            }
        });
    }

    private int CountOnMap(string prototype)
    {
        return SEntMan.AllEntities<MetaDataComponent>().Count(x => x.Comp.EntityPrototype?.ID == prototype);
    }
}
