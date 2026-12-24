// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Atmos;

/// <summary>
///     A cast collar with cut corners round the gauge of a tank.
/// </summary>
public sealed class TankCollar : PanelContainer
{
    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);
        const int cut = 9;
        for (var y = 0; y < height; y++)
        {
            var inset = Math.Max(0, cut - Math.Min(y, height - 1 - y));
            pen.Rect(inset, y, width - inset * 2, 1, DevicePalettes.Outline);
            if (y == 0 || y == height - 1)
                continue;

            pen.Rect(inset + 1, y, width - inset * 2 - 2, 1, y == 1 ? DevicePalettes.Paper : DevicePalettes.SteelDark);
            pen.Rect(inset + 1, y, 1, 1, DevicePalettes.Steel);
        }

        foreach (var x in new[] { 5, width - 8 })
        {
            foreach (var y in new[] { cut + 3, height - cut - 6 })
            {
                pen.Rect(x, y, 3, 3, DevicePalettes.Outline);
                pen.Rect(x, y, 2, 2, DevicePalettes.Steel);
            }
        }
    }
}

/// <summary>
///     A short brass tube between two parts, with an arrow the way the gas goes.
/// </summary>
public sealed class TankTube : Control
{
    public TankTube()
    {
        SetSize = new Vector2(24, 16);
        HorizontalAlignment = HAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        pen.Rect(1, 0, 10, 8, DevicePalettes.Outline);
        pen.Rect(2, 0, 8, 8, DevicePalettes.Copper);
        pen.Rect(3, 0, 1, 8, DevicePalettes.CopperLight);
        pen.Rect(8, 0, 2, 8, DevicePalettes.CopperDark);
        for (var i = 0; i < 3; i++)
        {
            pen.Rect(3 + i, 3 + i, 6 - i * 2, 1, DevicePalettes.Outline);
        }
    }
}

/// <summary>
///     The quick coupling of a breathing mask: an empty socket, or a nut with the end of a hose.
/// </summary>
public sealed class MaskCoupling : Control
{
    public bool Connected;

    public MaskCoupling()
    {
        SetSize = new Vector2(80, 48);
        HorizontalAlignment = HAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        pen.Part(6, 0, 28, 6, DevicePalettes.SteelDark, DevicePalettes.Steel);

        if (!Connected)
        {
            // The threads and the hole.
            pen.Part(12, 5, 16, 9, DevicePalettes.CopperDark, DevicePalettes.Copper);
            for (var i = 0; i < 3; i++)
            {
                pen.Rect(13, 7 + i * 2, 14, 1, DevicePalettes.Outline);
            }

            pen.Rect(15, 11, 10, 3, DevicePalettes.Outline);
            return;
        }

        for (var y = 14; y < 24; y++)
        {
            var ring = y % 3 == 0;
            pen.Rect(ring ? 12 : 13, y, ring ? 16 : 14, 1, DevicePalettes.Outline);
            pen.Rect(ring ? 13 : 14, y, ring ? 14 : 12, 1, ring ? DevicePalettes.SteelDark : DevicePalettes.Bakelite);
        }

        pen.Part(9, 5, 22, 10, DevicePalettes.Copper, DevicePalettes.CopperLight);
        for (var x = 12; x < 30; x += 3)
        {
            pen.Rect(x, 7, 1, 7, DevicePalettes.CopperDark);
        }
    }
}
