// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Terminal; // BW
using Content.Client._BW.Vending; // BW
using Content.Client.UserInterface.Controls;
using Content.Client.VendingMachines.UI; // BW
using Content.Trauma.Shared.VendingMachines;
using Content.Shared.Stacks;
using Robust.Client.Player;
using Robust.Shared.Timing;
using Robust.Shared.Input;

namespace Content.Trauma.Client.VendingMachines.UI;

[GenerateTypedNameReferences]
public sealed partial class ShopVendorWindow : TerminalWindow // BW
{
    [Dependency] private IComponentFactory _factory = default!;
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    private readonly ShopVendorSystem _vendor;

    /// <summary>
    /// Event fired with the listing index to purchase.
    /// </summary>
    public event Action<int>? OnItemSelected;

    private EntityUid _owner;
    private readonly List<(ListContainerButton Button, VendingMachineItem Item)> _buttons = new(); // BW
    private uint? _balance; // BW: null until the first update

    public ShopVendorWindow()
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        _vendor = _entMan.System<ShopVendorSystem>();

        VendingContents.SearchBar = SearchBar;
        VendingContents.DataFilterCondition += DataFilterCondition;
        VendingContents.GenerateItem += GenerateButton;
        VendingContents.ItemKeyBindDown += (args, data) =>
        {
            if (args.Function == EngineKeyFunctions.UIClick)
                OnItemSelected?.Invoke(((ShopVendorListingData) data).Index);
        };
        SearchBar.OnTextChanged += _ => EmptyLabel.Visible = VendingContents.Data.Count == 0; // BW: after the list has filtered itself
    }

    public void SetEntity(EntityUid owner)
    {
        _owner = owner;
        Showcase.SetMachine(_entMan, owner); // BW

        if (!_entMan.TryGetComponent<ShopVendorComponent>(owner, out var comp))
            return;

        var pack = _proto.Index(comp.Pack);
        Populate(pack.Listings);

        UpdateBalance();
    }

    private void UpdateBalance(uint balance)
    {
        if (_balance == balance)
            return;

        _balance = balance;

        Showcase.SetBalance(balance); // BW

        // disable items that are too expensive to buy
        foreach (var (button, item) in _buttons)
        {
            // BW start
            if (button.Data is ShopVendorListingData data)
                UpdateItem(button, item, data);
            // BW end
        }

        UpdateSummary(); // BW
    }

    // BW start
    /// <summary>The stock never runs out here, so it counts what there is enough money for.</summary>
    private void UpdateSummary()
    {
        if (!_entMan.TryGetComponent<ShopVendorComponent>(_owner, out var comp))
            return;

        var listings = _proto.Index(comp.Pack).Listings;
        var affordable = 0;
        foreach (var listing in listings)
        {
            if (listing.Cost <= (_balance ?? 0))
                affordable++;
        }

        Showcase.SetSummary(Loc.GetString("bw-terminal-vending-affordable"), affordable, listings.Count, []);
    }

    private void UpdateItem(ListContainerButton button, VendingMachineItem item, ShopVendorListingData data)
    {
        button.Disabled = data.Cost > (_balance ?? 0);
        item.SetValue(data.Cost.ToString(), !button.Disabled);
    }

    private void UpdateStatus()
    {
        if (!_entMan.TryGetComponent<ShopVendorComponent>(_owner, out var comp))
            return;

        Showcase.SetStatus(comp.Denying ? VendingStatus.Denied
            : comp.Ejecting != null ? VendingStatus.Ejecting
            : VendingStatus.Ready);
    }
    // BW end

    private void UpdateBalance()
    {
        if (_player.LocalEntity is {} user)
            UpdateBalance(_vendor.GetBalance(_owner, user));
    }

    private bool DataFilterCondition(string filter, ListData data)
    {
        if (data is not ShopVendorListingData { Text: var text })
            return false;

        if (string.IsNullOrEmpty(filter))
            return true;

        return text.Contains(filter, StringComparison.CurrentCultureIgnoreCase);
    }

    private void GenerateButton(ListData data, ListContainerButton button)
    {
        if (data is not ShopVendorListingData cast)
            return;

        // BW start
        _buttons.RemoveAll(entry => entry.Button.Disposed);
        var item = new VendingMachineItem(button, cast.ItemId, cast.Text);
        _buttons.Add((button, item));
        UpdateItem(button, item, cast);
        button.OnMouseEntered += _ => Showcase.ShowItem(_proto.Index(cast.ItemId),
            cast.Text,
            Loc.GetString("bw-terminal-vending-price"),
            cast.Cost.ToString());
        button.OnMouseExited += _ => Showcase.ShowSummary();
        // BW end
    }

    public void Populate(List<ShopListing> listings)
    {
        var listData = new List<ShopVendorListingData>();
        for (var i = 0; i < listings.Count; i++)
        {
            var listing = listings[i];
            var proto = _proto.Index(listing.Id);
            var text = listing.OverrideName != null ? Loc.GetString(listing.OverrideName) : proto.Name;

            if (proto.TryComp<StackComponent>(out var stack, _factory) && stack.Count > 1)
            {
                text += " ";
                text += Loc.GetString("shop-vendor-stack-suffix", ("count", stack.Count));
            }
            listData.Add(new ShopVendorListingData(i, listing.Id, text, listing.Cost));
        }

        _buttons.Clear();
        VendingContents.PopulateList(listData);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        UpdateBalance();
        UpdateStatus(); // BW
    }
}

public record ShopVendorListingData(int Index, EntProtoId ItemId, string Text, uint Cost) : ListData;
