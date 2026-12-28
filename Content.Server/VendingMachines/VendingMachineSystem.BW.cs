using Content.Server._BW.Economy;
using Content.Shared._BW.Economy;
using Content.Shared.Destructible;
using Content.Shared.VendingMachines;
using Content.Shared.VendingMachines.Components;

namespace Content.Server.VendingMachines;

public sealed partial class VendingMachineSystem
{
    [Dependency] private BankSystem _bank = default!;
    [Dependency] private VendingPriceSystem _vendingPrices = default!;

    private readonly HashSet<EntityUid> _purchases = new();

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

    private bool DeliverPurchase(
        Entity<VendingMachineComponent, VendingMachineEjectComponent> machine,
        InventoryType type,
        string item)
    {
        if (TerminatingOrDeleted(machine) || !CanVend(machine, type, item))
            return false;

        try
        {
            TryEjectVendorItem(machine, type, item, ShouldThrowVendItem((machine, machine)), null, machine, machine);
        }
        catch (Exception e)
        {
            Log.Error($"Failed to vend {item} from {ToPrettyString(machine)}: {e}");
        }

        return machine.Comp2.Ejecting;
    }

    private void FinishPurchase(Entity<VendingMachineComponent, VendingMachineEjectComponent> machine, bool delivered)
    {
        _purchases.Remove(machine);

        if (!delivered && !TerminatingOrDeleted(machine))
            Deny((machine, machine), ejectComponent: machine);
    }
}
