using Content.Server.Cloning;
using Content.Shared._BW.Economy;
using Content.Shared.Cloning.Events;

namespace Content.Server._BW.Economy;

public sealed partial class BankSystem
{
    private void InitializeCash()
    {
        SubscribeLocalEvent<BankCashComponent, CloningItemEvent>(OnCashCloned, after: [typeof(CloningSystem)]);
    }

    private void OnCashCloned(Entity<BankCashComponent> ent, ref CloningItemEvent args)
    {
        _stack.SetCount((args.CloneUid, null), 0);
    }
}
