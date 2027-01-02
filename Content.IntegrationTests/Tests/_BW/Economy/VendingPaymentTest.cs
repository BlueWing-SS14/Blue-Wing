using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._BW.Economy;
using Content.Server.Database;
using Content.Server.Power.Components;
using Content.Server.VendingMachines;
using Content.Server.VendingMachines.Components;
using Content.Shared._BW.Economy;
using Content.Shared.Access.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Destructible;
using Content.Shared.Emag.Components;
using Content.Shared.Emag.Systems;
using Content.Shared.VendingMachines;
using Content.Shared.VendingMachines.Components;
using Robust.Server.Player;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._BW.Economy;

[TestFixture]
public sealed class VendingPaymentTest : GameTest
{
    private const string Item = "VendingPaymentItem";
    private const string OtherItem = "VendingPaymentOtherItem";
    private const string PaidMachine = "VendingPaymentPaidMachine";
    private const string SlowMachine = "VendingPaymentSlowMachine";
    private const string FreeMachine = "VendingPaymentFreeMachine";
    private const int Price = 30;

    [TestPrototypes]
    private const string TestPrototypes = $@"
- type: entity
  parent: BaseItem
  id: {Item}

- type: entity
  parent: BaseItem
  id: {OtherItem}

- type: vendingMachineInventory
  id: VendingPaymentPaidInventory
  startingInventory:
    {Item}: 3
    {OtherItem}: 3

- type: vendingMachineInventory
  id: VendingPaymentFreeInventory
  startingInventory:
    {Item}: 3

- type: vendingPrices
  id: VendingPaymentPaidInventory
  default: 500
  prices:
    {Item}: 30

- type: entity
  parent: BaseVendingMachine
  id: {PaidMachine}
  components:
  - type: VendingMachine
    pack: VendingPaymentPaidInventory
  - type: VendingMachineEject
    ejectDelay: 0
  - type: Sprite
    sprite: error.rsi

- type: entity
  parent: {PaidMachine}
  id: {SlowMachine}
  components:
  - type: VendingMachineEject
    ejectDelay: 1

- type: entity
  parent: BaseVendingMachine
  id: {FreeMachine}
  components:
  - type: VendingMachine
    pack: VendingPaymentFreeInventory
  - type: VendingMachineEject
    ejectDelay: 0
  - type: Sprite
    sprite: error.rsi
";

    public override PoolSettings PoolSettings => new() { Connected = true, DummyTicker = false, Dirty = true };

    private IServerDbManager Db => Server.ResolveDependency<IServerDbManager>();
    private BankSystem Bank => Server.System<BankSystem>();
    private EntityUid User => Server.ResolveDependency<IPlayerManager>().Sessions.Single().AttachedEntity!.Value;
    private EntityCoordinates Coordinates => SEntMan.GetComponent<TransformComponent>(User).Coordinates;

    [Test]
    public async Task PurchaseIsPaidOnce()
    {
        await SetBalance(1000);
        var machine = await SpawnMachine(PaidMachine);

        await Server.WaitPost(() =>
        {
            for (var i = 0; i < 10; i++)
            {
                RaiseEject(machine, Item);
            }
        });
        await Pair.RunTicksSync(10);

        Assert.That(await GetBalance(), Is.EqualTo(1000 - Price));
        Assert.That(CountItems(Item), Is.EqualTo(1));
        Assert.That(GetStock(machine, Item), Is.EqualTo(2));
    }

    [Test]
    public async Task ClaimedInventoryTypeDoesNotChangePrice()
    {
        await SetBalance(1000);
        var machine = await SpawnMachine(PaidMachine);
        var paid = 0;

        foreach (var type in Enum.GetValues<InventoryType>())
        {
            await Server.WaitPost(() =>
            {
                ResetCooldown();
                RaiseEject(machine, Item, type);
            });
            await Pair.RunTicksSync(10);

            paid += Price;
            Assert.That(await GetBalance(), Is.EqualTo(1000 - paid), $"{type} was not paid for");
        }

        Assert.That(CountItems(Item), Is.EqualTo(3));
    }

    [Test]
    public async Task PoorCustomerGetsNothing()
    {
        await SetBalance(499);
        var machine = await SpawnMachine(PaidMachine);

        await Server.WaitPost(() => RaiseEject(machine, OtherItem));
        await Pair.RunTicksSync(10);

        Assert.That(await GetBalance(), Is.EqualTo(499));
        Assert.That(CountItems(OtherItem), Is.Zero);
        Assert.That(GetStock(machine, OtherItem), Is.EqualTo(3));
    }

    [Test]
    public async Task UnavailableItemIsNotPaid()
    {
        await SetBalance(1000);
        var machine = await SpawnMachine(PaidMachine);

        await Server.WaitPost(() =>
        {
            RaiseEject(machine, "VendingPaymentUnknownItem");
            SEntMan.GetComponent<VendingMachineComponent>(machine).Inventory[Item].Amount = 0;
            RaiseEject(machine, Item);
            SEntMan.GetComponent<VendingMachineComponent>(machine).Broken = true;
            RaiseEject(machine, OtherItem);
        });
        await Pair.RunTicksSync(10);

        Assert.That(await GetBalance(), Is.EqualTo(1000));
        Assert.That(CountItems(Item) + CountItems(OtherItem), Is.Zero);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task FailedDeliveryIsRefunded(bool throws)
    {
        await SetBalance(1000);
        var machine = await SpawnMachine(PaidMachine);
        bool? delivered = null;

        await Server.WaitAssertion(() =>
        {
            Assert.That(Bank.TryPurchase(User, machine, Item, Price, () => throws ? throw new InvalidOperationException() : Task.FromResult(false), result => delivered = result), Is.True);
        });
        await Pair.RunTicksSync(10);

        Assert.That(delivered, Is.False);
        Assert.That(await GetBalance(), Is.EqualTo(1000));
    }

    [Test]
    [TestCase(FreeMachine, false)]
    [TestCase(PaidMachine, true)]
    public async Task FreeAndEmaggedMachinesDoNotCharge(string prototype, bool emagged)
    {
        await SetBalance(1000);
        var machine = await SpawnMachine(prototype);

        await Server.WaitPost(() =>
        {
            if (emagged)
                SEntMan.EnsureComponent<EmaggedComponent>(machine).EmagType |= EmagType.Interaction;

            RaiseEject(machine, Item);
        });
        await Pair.RunTicksSync(10);

        Assert.That(await GetBalance(), Is.EqualTo(1000));
        Assert.That(CountItems(Item), Is.EqualTo(1));
    }

    [Test]
    public async Task MachinesOutsideStationDoNotCharge()
    {
        await SetBalance(1000);
        var map = await Pair.CreateTestMap();
        var machine = await SpawnMachine(PaidMachine, map.GridCoords);

        await Server.WaitPost(() => RaiseEject(machine, Item));
        await Pair.RunTicksSync(10);

        Assert.That(await GetBalance(), Is.EqualTo(1000));
        Assert.That(CountItems(Item), Is.EqualTo(1));
    }

    [Test]
    public async Task HitsStillDispenseForFree()
    {
        await SetBalance(1000);
        var machine = await SpawnMachine(PaidMachine);

        await Server.WaitPost(() =>
        {
            SEntMan.EnsureComponent<VendingMachineDispenseOnHitComponent>(machine).Chance = 1f;
            var damage = new DamageSpecifier { DamageDict = { ["Blunt"] = 5 } };
            Server.System<DamageableSystem>().TryChangeDamage(machine, damage, ignoreResistances: true);
        });
        await Pair.RunTicksSync(10);

        Assert.That(CountItems(Item) + CountItems(OtherItem), Is.EqualTo(1));
        Assert.That(await GetBalance(), Is.EqualTo(1000));
    }

    [Test]
    public async Task HitDoesNotReplacePaidItem()
    {
        await SetBalance(1000);
        var machine = await SpawnMachine(SlowMachine);

        await Server.WaitPost(() => RaiseEject(machine, Item));
        await Pair.RunTicksSync(5);
        Assert.That(await GetBalance(), Is.EqualTo(1000 - Price));
        Assert.That(CountItems(Item), Is.Zero);

        await Server.WaitPost(() =>
        {
            SEntMan.GetComponent<VendingMachineComponent>(machine).Inventory[Item].Amount = 0;
            Server.System<VendingMachineSystem>().EjectRandom(machine, true, true);
        });
        Assert.That(CountItems(OtherItem), Is.EqualTo(1));

        await Pair.RunSeconds(2);
        Assert.That(CountItems(Item), Is.EqualTo(1));
        Assert.That(CountItems(OtherItem), Is.EqualTo(1));
    }

    [Test]
    public async Task DeletedMachineRefundsPendingPurchase()
    {
        await SetBalance(1000);
        var machine = await SpawnMachine(SlowMachine);
        await Server.WaitPost(() => RaiseEject(machine, Item));
        await Pair.RunTicksSync(5);
        Assert.That(await GetBalance(), Is.EqualTo(1000 - Price));

        await Server.WaitPost(() => SDeleteNow(machine));
        await Pair.RunTicksSync(10);
        Assert.That(CountItems(Item), Is.Zero);
        Assert.That(await GetBalance(), Is.EqualTo(1000));
    }

    [Test]
    public async Task DestroyedMachineDropsPaidItem()
    {
        await SetBalance(1000);
        var machine = await SpawnMachine(SlowMachine);

        await Server.WaitPost(() => RaiseEject(machine, Item));
        await Pair.RunTicksSync(5);
        Assert.That(CountItems(Item), Is.Zero);

        await Server.WaitPost(() => Server.System<SharedDestructibleSystem>().DestroyEntity(machine));
        await Pair.RunSeconds(2);

        Assert.That(SEntMan.Deleted(machine), Is.True);
        Assert.That(CountItems(Item), Is.EqualTo(1));
    }

    [Test]
    [TestCase(FreeMachine, false)]
    [TestCase(PaidMachine, true)]
    public async Task PaidMachineCanBeEmagged(string prototype, bool handled)
    {
        var machine = await SpawnMachine(prototype);

        await Server.WaitAssertion(() =>
        {
            var ev = new GotEmaggedEvent(User, EmagType.Interaction);
            SEntMan.EventBus.RaiseLocalEvent(machine, ref ev);
            Assert.That(ev.Handled, Is.EqualTo(handled));
        });
    }

    [Test]
    public async Task PricesMatchPublicMachines()
    {
        await Server.WaitAssertion(() =>
        {
            var machines = SProtoMan.EnumeratePrototypes<EntityPrototype>()
                .Where(p => !p.Abstract && p.TryComp<VendingMachineComponent>(out _, SEntMan.ComponentFactory))
                .ToLookup(p =>
                {
                    p.TryComp<VendingMachineComponent>(out var vending, SEntMan.ComponentFactory);
                    return vending!.PackPrototypeId.Id;
                });

            var feast = SProtoMan.Index(FeastPrototype.Default).Stock;

            Assert.Multiple(() =>
            {
                foreach (var prices in SProtoMan.EnumeratePrototypes<VendingPricesPrototype>())
                {
                    if (!SProtoMan.TryIndex<VendingMachineInventoryPrototype>(prices.ID, out var inventory))
                    {
                        Assert.Fail($"{prices.ID} is not a vending machine inventory");
                        continue;
                    }

                    Assert.That(BankLimits.IsValidAmount(prices.Default), Is.True, $"{prices.ID} has an invalid default price");

                    foreach (var (item, price) in prices.Prices)
                    {
                        Assert.That(price, Is.InRange(0, BankLimits.MaxBalance), $"{item} in {prices.ID}");
                        Assert.That(inventory.StartingInventory.ContainsKey(item) || inventory.ContrabandInventory?.ContainsKey(item) == true ||
                                    feast.GetValueOrDefault(prices.ID)?.ContainsKey(item) == true,
                            Is.True,
                            $"{prices.ID} does not sell {item}");
                    }

                    foreach (var machine in machines[prices.ID])
                    {
                        Assert.That(machine.TryComp<AccessReaderComponent>(out _, SEntMan.ComponentFactory),
                            Is.False,
                            $"{machine.ID} belongs to a department and has to stay free");
                    }
                }
            });
        });
    }

    private async Task<EntityUid> SpawnMachine(string prototype, EntityCoordinates? coordinates = null)
    {
        EntityUid machine = default;
        await Server.WaitPost(() =>
        {
            machine = SEntMan.SpawnAtPosition(prototype, coordinates ?? Coordinates);
            SEntMan.GetComponent<ApcPowerReceiverComponent>(machine).NeedsPower = false;
        });
        await Pair.RunTicksSync(5);
        return machine;
    }

    private void RaiseEject(EntityUid machine, string item, InventoryType type = InventoryType.Regular)
    {
        var message = new VendingMachineEjectMessage(type, item) { Actor = User, UiKey = VendingMachineUiKey.Key };
        SEntMan.EventBus.RaiseLocalEvent(machine, message);
    }

    private void ResetCooldown()
    {
        Assert.That(Bank.TryGetAccount(User, out var account), Is.True);
#pragma warning disable RA0002
        account.Comp.NextRequest = TimeSpan.Zero;
#pragma warning restore RA0002
    }

    private int CountItems(string prototype)
    {
        return SEntMan.AllEntities<MetaDataComponent>().Count(e => e.Comp.EntityPrototype?.ID == prototype);
    }

    private uint GetStock(EntityUid machine, string item)
    {
        return SEntMan.GetComponent<VendingMachineComponent>(machine).Inventory[item].Amount;
    }

    private async Task<int> GetAccountId()
    {
        int? id = null;
        await Server.WaitAssertion(() =>
        {
            Assert.That(Bank.TryGetAccount(User, out var account), Is.True);
            id = account.Comp.AccountId;
        });

        Assert.That(id, Is.Not.Null);
        return id!.Value;
    }

    private async Task<int> GetBalance()
    {
        return (await Db.GetBankAccount(await GetAccountId()))!.Value.Balance;
    }

    private async Task SetBalance(int balance)
    {
        Assert.That(await Db.DepositToBankAccount(await GetAccountId(), balance), Is.EqualTo(balance));
    }
}
