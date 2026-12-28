using System.Numerics;
using Content.Client._BW.Economy;
using Content.Shared._BW.Economy;

namespace Content.Client.VendingMachines.UI;

public sealed partial class VendingMachineMenu
{
    private static readonly Vector2 PaidSize = new(760, 570);

    private BankAccountInfo? _account;
    private bool _paid;

    private BankSystem Bank => _entMan.System<BankSystem>();

    private void EnlargeForPrices()
    {
        if (IsPaid())
            SetSize = PaidSize;
    }

    private bool IsPaid()
    {
        return _entMan.System<VendingPriceSystem>().IsPaid(_machine);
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
        return _paid ? Bank.FormatCredits(GetPrice(key)) : null;
    }

    private bool IsPaymentOutdated()
    {
        return _account != Bank.Account || _paid != IsPaid();
    }

    private void UpdateBalance()
    {
        _account = Bank.Account;
        _paid = IsPaid();
        Showcase.SetBalance(_paid ? Bank.FormatCredits(_account?.Balance ?? 0) : null);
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
