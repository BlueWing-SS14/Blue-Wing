// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Content.Client.Stylesheets.StylesheetHelpers;

namespace Content.Client.Stylesheets;

/// <summary>
///     Parts mounted on the light shells of devices. Screens get a thick black rim there, so that the glass, the keys
///     and the shell do not run together.
/// </summary>
[DeviceSheetlet]
public sealed class ShellSheetlet : Sheetlet<DeviceStylesheet>
{
    public override StyleRule[] GetRules(DeviceStylesheet sheet, object config)
    {
        var plate = DeviceSheetlet.Box(sheet, "shell_plate.png", 4);
        plate.SetContentMarginOverride(StyleBox.Margin.All, 6);

        var screen = Rimmed(sheet, "shell_screen.png");
        screen.SetContentMarginOverride(StyleBox.Margin.Horizontal, 8);
        screen.SetContentMarginOverride(StyleBox.Margin.Vertical, 5);

        var well = Rimmed(sheet, "shell_well.png");
        well.SetContentMarginOverride(StyleBox.Margin.All, 4);

        return
        [
            Panel(DeviceClass.Plate, plate),
            Panel(DeviceClass.Screen, screen),
            Panel(DeviceClass.Well, well),
            Text(DeviceClass.Marking),
            Text(StyleClass.LabelSubText),
            Text(StyleClass.LabelWeak),
            Text("WindowFooterText"),
        ];
    }

    /// <summary>
    ///     The rim lies outside the panel, so windows keep their layout.
    /// </summary>
    private static StyleBoxTexture Rimmed(DeviceStylesheet sheet, string texture)
    {
        var box = DeviceSheetlet.Box(sheet, texture, 8);
        box.Mode = StyleBoxTexture.StretchMode.Tile;
        box.SetExpandMargin(StyleBox.Margin.All, 4);
        return box;
    }

    private static StyleRule Panel(string cls, StyleBox box)
    {
        return new StyleRule(new InsideShellSelector(E<PanelContainer>().Class(cls)),
            [new StyleProperty(PanelContainer.StylePropertyPanel, box)]);
    }

    private static StyleRule Text(string cls)
    {
        return new StyleRule(new InsideShellSelector(E<Label>().Class(cls)),
            [new StyleProperty(Label.StylePropertyFontColor, DevicePalettes.ShellInk)]);
    }
}
