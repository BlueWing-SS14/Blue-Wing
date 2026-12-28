// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Device;

/// <summary>
///     Slots stamped in a body, with the fins of a heat exchanger behind them.
/// </summary>
public sealed class DeviceFins : Control
{
    public bool Copper { get; set; }

    public DeviceFins()
    {
        MinSize = new Vector2(40, 24);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);
        var count = MathF.Floor((width + 3) / 7);
        var left = MathF.Floor((width - count * 7 + 3) / 2);
        for (var i = 0; i < count; i++)
        {
            var x = left + i * 7;
            pen.Rect(x, 0, 4, height, DevicePalettes.Outline);
            pen.Rect(x + 1, 2, 1, height - 3, Copper ? DevicePalettes.CopperDark : DevicePalettes.SteelDark);
            pen.Rect(x + 2, 2, 1, height - 3, DevicePalettes.Well);
            // The bent lip under the slot catches the light.
            pen.Rect(x, height, 4, 1, DevicePalettes.SteelDark);
        }
    }
}
