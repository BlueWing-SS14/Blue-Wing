using System.Linq;
using Content.Server.Chat.Managers;
using Content.Server.GameTicking;
using Content.Server.Holiday;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.VendingMachines;
using Content.Shared.VendingMachines.Components;
using Robust.Shared.Configuration;
using Robust.Shared.Random;

namespace Content.Server._BW.Economy;

public sealed partial class FeastSystem : EntitySystem
{
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IRobustRandom _random = default!;

    [ViewVariables(VVAccess.ReadWrite)]
    public bool Feast;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<HolidaysRefreshedEvent>(OnHolidaysRefreshed);
        SubscribeLocalEvent<GameRunLevelChangedEvent>(OnRunLevelChanged);
    }

    public void AddStock(Entity<VendingMachineComponent> machine)
    {
        if (!Feast || !ProtoMan.Index(FeastPrototype.Default).Stock.TryGetValue(machine.Comp.PackPrototypeId, out var stock))
            return;

        foreach (var (item, amount) in stock)
        {
            if (machine.Comp.Inventory.TryGetValue(item, out var entry))
                entry.Amount += amount;
            else
                machine.Comp.Inventory.Add(item, new VendingMachineInventoryEntry(InventoryType.Regular, item, amount));
        }

        Dirty(machine);
    }

    private void OnHolidaysRefreshed(HolidaysRefreshedEvent ev)
    {
        var feast = ProtoMan.Index(FeastPrototype.Default);
        Feast = _cfg.GetCVar(CCVars.HolidaysEnabled) &&
                (ev.Holidays.Any(holiday => feast.Holidays.Contains(holiday.ID)) || _random.Prob(feast.Chance));
    }

    private void OnRunLevelChanged(GameRunLevelChangedEvent ev)
    {
        if (Feast && ev.New == GameRunLevel.InRound)
            _chat.DispatchServerAnnouncement(Loc.GetString("feast-announcement"));
    }
}
