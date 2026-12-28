using System.Diagnostics.CodeAnalysis;
using Content.Shared.Emag.Systems;
using Content.Shared.Station.Systems;
using Content.Shared.VendingMachines.Components;
using Robust.Shared.Prototypes;

namespace Content.Shared._BW.Economy;

public sealed partial class VendingPriceSystem : EntitySystem
{
    [Dependency] private EmagSystem _emag = default!;
    [Dependency] private StationSystem _station = default!;

    public bool IsPaid(Entity<VendingMachineComponent?> machine)
    {
        return TryGetPrices(machine, out _);
    }

    public int GetPrice(Entity<VendingMachineComponent?> machine, EntProtoId item)
    {
        return TryGetPrices(machine, out var prices)
            ? prices.Prices.GetValueOrDefault(item, prices.Default)
            : 0;
    }

    private bool TryGetPrices(
        Entity<VendingMachineComponent?> machine,
        [NotNullWhen(true)] out VendingPricesPrototype? prices)
    {
        prices = null;

        return Resolve(machine, ref machine.Comp, false) &&
               !_emag.CheckFlag(machine, EmagType.Interaction) &&
               ProtoMan.TryIndex(machine.Comp.PackPrototypeId.Id, out prices) &&
               _station.GetOwningStation(machine.Owner) != null;
    }
}
