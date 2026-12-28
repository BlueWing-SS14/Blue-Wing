// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Thief;

/// <summary>
///     The zip of a backpack. A click pulls it shut, and that is the end of choosing.
/// </summary>
public sealed class BackpackZip : BaseButton
{
    private readonly Font _font;

    public string Text { get; set; } = string.Empty;

    public BackpackZip()
    {
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        MouseFilter = MouseFilterMode.Stop;
        SetHeight = 44;
        HorizontalExpand = true;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var pressed = DrawMode == DrawModeEnum.Pressed;

        // The tab with the word hangs on the slider, so the zip is open to the right of it.
        const float tab = 104;
        var slider = pressed ? width - tab - 8 : 6;
        pen.Rect(0, 5, width, 11, DevicePalettes.Strap);
        pen.Rect(0, 4, width, 1, DevicePalettes.Outline);
        pen.Rect(0, 16, width, 1, DevicePalettes.Outline);
        for (var x = 0f; x < width - 2; x += 4)
        {
            var open = x > slider + 10;
            pen.Rect(x, open ? 6 : 8, 2, 3, DevicePalettes.Steel);
            pen.Rect(x + 2, open ? 12 : 10, 2, 3, DevicePalettes.SteelDark);
            if (open)
                pen.Rect(x, 9, 4, 3, DevicePalettes.Outline);
        }

        var metal = Disabled ? DevicePalettes.SteelDark : IsHovered ? DevicePalettes.CopperLight : DevicePalettes.Copper;
        pen.Part(slider, 3, 12, 15, metal, Disabled ? DevicePalettes.Steel : DevicePalettes.CopperLight);
        pen.Rect(slider + 9, 9, 8, 3, DevicePalettes.Outline);
        pen.Rect(slider + 10, 10, 6, 1, metal);
        pen.Part(slider + 15, 1, tab - 15, 19, metal, Disabled ? DevicePalettes.Steel : DevicePalettes.CopperLight);
        pen.Text(_font, Text, slider + 15 + (tab - 15) / 2, 10.5f, Disabled ? DevicePalettes.TextDim : DevicePalettes.Ink);
    }
}
