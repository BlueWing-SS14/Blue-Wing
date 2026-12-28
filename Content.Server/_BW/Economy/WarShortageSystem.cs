using System.Linq;
using Content.Server.GameTicking.Rules;
using Content.Server.NukeOps;
using Content.Shared._BW.Economy;
using Content.Shared.GameTicking;
using Content.Shared.NukeOps;
using Content.Shared.VendingMachines.Components;
using Robust.Shared.Random;

namespace Content.Server._BW.Economy;

public sealed partial class WarShortageSystem : EntitySystem
{
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private VendingPriceSystem _prices = default!;

    private bool _soldOut;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<WarDeclaredEvent>(OnWarDeclared, after: [typeof(ServerNukeopsRuleSystem)]);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    private void OnWarDeclared(ref WarDeclaredEvent ev)
    {
        if (_soldOut || ev.Status != WarConditionStatus.WarReady)
            return;

        _soldOut = true;
        var percent = ProtoMan.Index(BankTariffPrototype.Default).WarSoldOutPercent;

        var query = EntityQueryEnumerator<VendingMachineComponent>();
        while (query.MoveNext(out var uid, out var machine))
        {
            if (_prices.IsPaid((uid, machine)))
                SellOut((uid, machine), percent);
        }
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        _soldOut = false;
    }

    private void SellOut(Entity<VendingMachineComponent> machine, int percent)
    {
        var stock = machine.Comp.Inventory.Values.Where(entry => entry.Amount > 0).ToList();
        var count = (stock.Count * percent + 50) / 100;
        if (count == 0)
            return;

        _random.Shuffle(stock);
        foreach (var entry in stock.Take(count))
        {
            entry.Amount = 0;
        }

        Dirty(machine);
    }
}
