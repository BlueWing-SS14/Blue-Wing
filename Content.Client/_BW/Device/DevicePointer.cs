// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Device;

/// <summary>
///     The same brass triangle as the mark of a <see cref="DeviceDial"/>, put over the counter that the mark follows.
/// </summary>
public sealed class DevicePointer : Control
{
    public DevicePointer()
    {
        SetSize = new Vector2(18, 14);
        HorizontalAlignment = HAlignment.Center;
        VerticalAlignment = VAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        for (var row = 0; row < 6; row++)
        {
            var half = MathF.Round(3 - row * 0.6f);
            pen.Rect(3 - half, row, half * 2 + 3, 1, DevicePalettes.Outline);
            if (row is 0 or 5)
                continue;

            pen.Rect(4 - half, row, half + 1, 1, DevicePalettes.CopperLight);
            pen.Rect(4, row, half + 1, 1, DevicePalettes.Copper);
        }
    }
}
