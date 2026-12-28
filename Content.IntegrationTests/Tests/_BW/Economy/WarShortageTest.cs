using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.GameTicking;
using Content.Shared.Emag.Components;
using Content.Shared.Emag.Systems;
using Content.Shared.NukeOps;
using Content.Shared.VendingMachines.Components;
using Robust.Server.Player;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._BW.Economy;

[TestFixture]
public sealed class WarShortageTest : GameTest
{
    private const string PaidMachine = "WarShortagePaidMachine";
    private const string SmallMachine = "WarShortageSmallMachine";
    private const string FreeMachine = "WarShortageFreeMachine";

    [TestPrototypes]
    private const string TestPrototypes = $@"
- type: vendingMachineInventory
  id: WarShortagePaidInventory
  startingInventory:
    Crowbar: 3
    Wrench: 3
    Screwdriver: 3
    Wirecutter: 3
    Welder: 3

- type: vendingPrices
  id: WarShortagePaidInventory
  default: 10

- type: vendingMachineInventory
  id: WarShortageSmallInventory
  startingInventory:
    Crowbar: 3

- type: vendingPrices
  id: WarShortageSmallInventory
  default: 10

- type: vendingMachineInventory
  id: WarShortageFreeInventory
  startingInventory:
    Crowbar: 3
    Wrench: 3
    Screwdriver: 3

- type: entity
  parent: BaseVendingMachine
  id: {PaidMachine}
  components:
  - type: VendingMachine
    pack: WarShortagePaidInventory
  - type: Sprite
    sprite: error.rsi

- type: entity
  parent: {PaidMachine}
  id: {SmallMachine}
  components:
  - type: VendingMachine
    pack: WarShortageSmallInventory

- type: entity
  parent: {PaidMachine}
  id: {FreeMachine}
  components:
  - type: VendingMachine
    pack: WarShortageFreeInventory
";

    public override PoolSettings PoolSettings => new() { Connected = true, DummyTicker = false, Dirty = true };

    private EntityUid User => Server.ResolveDependency<IPlayerManager>().Sessions.Single().AttachedEntity!.Value;

    [Test]
    public async Task WarSellsOutPaidMachinesOnce()
    {
        EntityUid paid = default;
        EntityUid small = default;
        EntityUid free = default;
        EntityUid emagged = default;
        EntityUid outside = default;
        EntityUid declarator = default;

        await Server.WaitPost(() =>
        {
            var coordinates = SEntMan.GetComponent<TransformComponent>(User).Coordinates;
            paid = SEntMan.SpawnAtPosition(PaidMachine, coordinates);
            small = SEntMan.SpawnAtPosition(SmallMachine, coordinates);
            free = SEntMan.SpawnAtPosition(FreeMachine, coordinates);
            emagged = SEntMan.SpawnAtPosition(PaidMachine, coordinates);
            outside = SEntMan.Spawn(PaidMachine, MapCoordinates.Nullspace);
            declarator = SEntMan.SpawnAtPosition("NukeOpsDeclarationOfWar", coordinates);

            var emag = SEntMan.EnsureComponent<EmaggedComponent>(emagged);
#pragma warning disable RA0002
            emag.EmagType |= EmagType.Interaction;
#pragma warning restore RA0002
            Server.System<ServerGameTicker>().StartGameRule(BankTest.WarRule);
        });

        await Server.WaitPost(() => DeclareWar(declarator));
        await Pair.RunTicksSync(5);
        Assert.That(CountSoldOut(paid), Is.Zero, "The first press only checks whether war is possible");

        await Server.WaitPost(() => DeclareWar(declarator));
        await Pair.RunTicksSync(5);

        var stock = GetStock(SEntMan, paid);
        var clientStock = GetStock(CEntMan, Client.EntMan.GetEntity(SEntMan.GetNetEntity(paid)));
        Assert.Multiple(() =>
        {
            Assert.That(stock.Values, Is.EquivalentTo(new uint[] { 0, 0, 3, 3, 3 }));
            Assert.That(clientStock, Is.EquivalentTo(stock));
            Assert.That(CountSoldOut(small), Is.Zero);
            Assert.That(CountSoldOut(free), Is.Zero);
            Assert.That(CountSoldOut(emagged), Is.Zero);
            Assert.That(CountSoldOut(outside), Is.Zero);
        });

        await Server.WaitPost(() =>
        {
            for (var i = 0; i < 5; i++)
            {
                DeclareWar(declarator);
            }
        });
        await Pair.RunTicksSync(5);
        Assert.That(GetStock(SEntMan, paid), Is.EquivalentTo(stock), "Only the first declaration sells the machines out");
    }

    private void DeclareWar(EntityUid declarator)
    {
        SEntMan.EventBus.RaiseLocalEvent(declarator, new WarDeclaratorActivateMessage(string.Empty) { Actor = User });
    }

    private int CountSoldOut(EntityUid machine)
    {
        return GetStock(SEntMan, machine).Values.Count(amount => amount == 0);
    }

    private static Dictionary<string, uint> GetStock(IEntityManager entMan, EntityUid machine)
    {
        return entMan.GetComponent<VendingMachineComponent>(machine).Inventory.ToDictionary(e => e.Key, e => e.Value.Amount);
    }
}
