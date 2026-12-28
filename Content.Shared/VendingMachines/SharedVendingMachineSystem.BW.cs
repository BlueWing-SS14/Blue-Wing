using Content.Shared._BW.Economy;
using Content.Shared.VendingMachines.Components;

namespace Content.Shared.VendingMachines;

public abstract partial class SharedVendingMachineSystem
{
    [Dependency] private VendingPriceSystem _prices = default!;

    protected virtual void StartPurchase(
        Entity<VendingMachineComponent, VendingMachineEjectComponent> machine,
        EntityUid user,
        InventoryType type,
        string item,
        int price)
    {
    }

    protected bool CanVend(
        Entity<VendingMachineComponent, VendingMachineEjectComponent> machine,
        InventoryType type,
        string item)
    {
        return !machine.Comp2.Ejecting &&
               !machine.Comp1.Broken &&
               _receiver.IsPowered(machine.Owner) &&
               GetEntry(machine, item, type, machine) is { Amount: > 0 };
    }

    private bool TryStartPurchase(
        Entity<VendingMachineComponent, VendingMachineEjectComponent> machine,
        EntityUid user,
        InventoryType type,
        string item)
    {
        var price = _prices.GetPrice((machine, machine), item);
        if (price <= 0 || !CanVend(machine, type, item))
            return false;

        StartPurchase(machine, user, type, item, price);
        return true;
    }
}
