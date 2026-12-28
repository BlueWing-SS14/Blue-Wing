using Content.Client._BW.Economy;
using Content.Shared._BW.Economy;

namespace Content.Client.VendingMachines.UI;

public sealed partial class VendingMachineMenu
{
    private const float PaidWidth = 760;

    private BankAccountInfo? _account;

    private BankSystem Bank => _entMan.System<BankSystem>();

    private void WidenForPrices()
    {
        if (_entMan.System<VendingPriceSystem>().IsPaid(_machine))
            SetWidth = PaidWidth;
    }

    private int GetPrice(VendorItemKey key)
    {
        return _entMan.System<VendingPriceSystem>().GetPrice(_machine, key.Prototype);
    }

    private bool CanAfford(VendorItemKey key)
    {
        var price = GetPrice(key);
        return price <= 0 || price <= (_account?.Balance ?? 0);
    }

    private string? GetPriceText(VendorItemKey key)
    {
        return _entMan.System<VendingPriceSystem>().IsPaid(_machine)
            ? Bank.FormatCredits(GetPrice(key))
            : null;
    }

    private bool TryUpdateAccount()
    {
        if (_account == Bank.Account)
            return false;

        _account = Bank.Account;
        return true;
    }

    private void UpdateBalance()
    {
        TryUpdateAccount();
        Showcase.SetBalance(_entMan.System<VendingPriceSystem>().IsPaid(_machine)
            ? Bank.FormatCredits(_account?.Balance ?? 0)
            : null);
    }

    private void UpdatePrices()
    {
        UpdateBalance();

        foreach (var (key, (button, item)) in _listItems)
        {
            item.SetPrice(GetPriceText(key), CanAfford(key));
            button.Disabled = !_enabled || _amounts.GetValueOrDefault(key) == 0 || !CanAfford(key);
        }

        if (_shown is { } shown)
            Showcase.SetPrice(GetPriceText(shown), CanAfford(shown));
    }
}
