// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Atmos;

/// <summary>
///     Where a sample of gas comes from: the open air or a pipe.
/// </summary>
public sealed class SampleIcon : Control
{
    public bool Pipe;

    public SampleIcon()
    {
        SetSize = new Vector2(28, 20);
        VerticalAlignment = VAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var color = DevicePalettes.Phosphor;
        if (Pipe)
        {
            pen.Rect(0, 1, 2, 8, color);
            pen.Rect(12, 1, 2, 8, color);
            pen.Rect(2, 3, 10, 1, color);
            pen.Rect(2, 6, 10, 1, color);
            return;
        }

        for (var row = 0; row < 3; row++)
        {
            for (var x = 0; x < 14; x++)
            {
                pen.Rect(x, 1 + row * 3 + (x / 3 % 2 == 0 ? 0 : 1), 1, 1, color);
            }
        }
    }
}
