using Content.Client.Stylesheets;

namespace Content.Client.VendingMachines.UI;

public sealed partial class VendingMachineItem
{
    public void SetPrice(string? price, bool affordable)
    {
        PriceColumn.Visible = price != null;
        PriceLabel.Text = price;
        PriceLabel.FontColorOverride = affordable ? TerminalPalette.Text : TerminalPalette.Dim;
    }
}
