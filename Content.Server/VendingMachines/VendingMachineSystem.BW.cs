using System.Threading.Tasks;
using Content.Server._BW.Economy;
using Content.Shared._BW.Economy;
using Content.Shared.Destructible;
using Content.Shared.VendingMachines;
using Content.Shared.VendingMachines.Components;

namespace Content.Server.VendingMachines;

public sealed partial class VendingMachineSystem
{
    [Dependency] private BankSystem _bank = default!;
    [Dependency] private FeastSystem _feast = default!;
    [Dependency] private VendingPriceSystem _vendingPrices = default!;

    private readonly HashSet<EntityUid> _purchases = new();
    private readonly Dictionary<EntityUid, TaskCompletionSource<bool>> _deliveries = new();

    protected override void OnMapInit(EntityUid uid, VendingMachineComponent component, MapInitEvent args)
    {
        base.OnMapInit(uid, component, args);
        _feast.AddStock((uid, component));
    }

    [SubscribeLocalEvent]
    private void OnEjectShutdown(Entity<VendingMachineEjectComponent> entity, ref ComponentShutdown args)
    {
        CompleteDelivery(entity, false);
    }

    private void CompleteDelivery(EntityUid machine, bool delivered)
    {
        if (_deliveries.Remove(machine, out var pending))
            pending.TrySetResult(delivered);
    }

    [SubscribeLocalEvent]
    private void OnVendingOpened(Entity<VendingMachineComponent> entity, ref BoundUIOpenedEvent args)
    {
        if (args.UiKey is VendingMachineUiKey.Key && _vendingPrices.IsPaid(entity.AsNullable()))
            _bank.ShowAccount(args.Actor);
    }

    [SubscribeLocalEvent]
    private void OnVendingDestroyed(Entity<VendingMachineEjectComponent> entity, ref DestructionEventArgs args)
    {
        EjectItem((entity, null, entity));
    }

    protected override void StartPurchase(
        Entity<VendingMachineComponent, VendingMachineEjectComponent> machine,
        EntityUid user,
        InventoryType type,
        string item,
        int price)
    {
        if (!_purchases.Add(machine))
            return;

        var started = _bank.TryPurchase(user,
            machine,
            item,
            price,
            () => DeliverPurchase(machine, type, item),
            delivered => FinishPurchase(machine, delivered));

        if (!started)
            FinishPurchase(machine, false);
    }

    private Task<bool> DeliverPurchase(
        Entity<VendingMachineComponent, VendingMachineEjectComponent> machine,
        InventoryType type,
        string item)
    {
        if (TerminatingOrDeleted(machine) || !CanVend(machine, type, item))
            return Task.FromResult(false);

        try
        {
            TryEjectVendorItem(machine, type, item, ShouldThrowVendItem((machine, machine)), null, machine, machine);
        }
        catch (Exception e)
        {
            Log.Error($"Failed to vend {item} from {ToPrettyString(machine)}: {e}");
        }

        if (!machine.Comp2.Ejecting || machine.Comp2.NextItemToEject?.Id != item || TerminatingOrDeleted(machine))
            return Task.FromResult(false);

        // A successful animation start is not proof that the item was spawned.
        var delivery = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _deliveries.Add(machine, delivery);
        return delivery.Task;
    }

    private void FinishPurchase(Entity<VendingMachineComponent, VendingMachineEjectComponent> machine, bool delivered)
    {
        _purchases.Remove(machine);

        if (!delivered && !TerminatingOrDeleted(machine))
            Deny((machine, machine), ejectComponent: machine);
    }
}
