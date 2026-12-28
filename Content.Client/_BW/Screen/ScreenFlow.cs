// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Screen;

/// <summary>
///     Which way the liquid goes between two parts of a screen, one above the other.
/// </summary>
public sealed class ScreenFlow : Control
{
    public enum Way : byte
    {
        Both,
        Down,
        Up,
        Drain,
    }

    public Way Direction;

    public ScreenFlow()
    {
        SetSize = new Vector2(44, 24);
        VerticalAlignment = VAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        if (Direction == Way.Drain)
        {
            for (var i = 0; i < 8; i++)
            {
                pen.Rect(7 + i, 2 + i, 2, 1, DevicePalettes.Rust);
                pen.Rect(14 - i, 2 + i, 2, 1, DevicePalettes.Rust);
            }

            return;
        }

        Arrow(pen, 5, true, Direction != Way.Up);
        Arrow(pen, 17, false, Direction != Way.Down);
    }

    private static void Arrow(DevicePen pen, float middle, bool down, bool on)
    {
        var color = on ? DevicePalettes.Phosphor : DevicePalettes.PhosphorDim;
        pen.Rect(middle - 1, down ? 1 : 6, 2, 5, color);
        for (var i = 0; i < 5; i++)
        {
            pen.Rect(middle - 5 + i, down ? 6 + i : 5 - i, 10 - 2 * i, 1, color);
        }
    }
}
