using Content.Shared._BW.Economy;

namespace Content.Client._BW.Economy;

public sealed class BankSystem : EntitySystem
{
    public BankAccountInfo? Account { get; private set; }

    public event Action? AccountUpdated;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<BankAccountInfoEvent>(OnAccountInfo);
    }

    private void OnAccountInfo(BankAccountInfoEvent ev)
    {
        Account = ev.Account;
        AccountUpdated?.Invoke();
    }
}
