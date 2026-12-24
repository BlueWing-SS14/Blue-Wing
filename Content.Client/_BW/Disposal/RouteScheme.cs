// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Disposal;

/// <summary>
///     A drawing cast on a piece of disposal pipe: a parcel that gets a tag, or a fork where tagged parcels turn off.
/// </summary>
public sealed class RouteScheme : Control
{
    private const float Main = 28;

    /// <summary>Whether it is a fork and not a pipe that puts tags on.</summary>
    public bool Fork { get; set; }

    public RouteScheme()
    {
        SetSize = new Vector2(240, 76);
        HorizontalAlignment = HAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        if (Fork)
        {
            pen.Rect(62, 0, 14, Main, DevicePalettes.Outline);
            pen.Rect(63, 0, 12, Main, DevicePalettes.SteelDark);
            pen.Rect(64, 0, 2, Main, DevicePalettes.Steel);
        }

        pen.Rect(0, Main - 7, 120, 14, DevicePalettes.Outline);
        pen.Rect(0, Main - 6, 120, 12, DevicePalettes.SteelDark);
        pen.Rect(0, Main - 5, 120, 2, DevicePalettes.Steel);

        // The flanges.
        foreach (var x in new[] { 2, 114 })
        {
            pen.Part(x, Main - 9, 4, 18, DevicePalettes.Steel, DevicePalettes.Paper);
        }

        Parcel(pen, 18, Main - 4, Fork);
        if (Fork)
        {
            pen.Part(59, 2, 20, 4, DevicePalettes.Steel, DevicePalettes.Paper);
            pen.Part(58, Main - 9, 22, 18, DevicePalettes.SteelDark, DevicePalettes.Steel);
            Tag(pen, 84, 6);
            Arrow(pen, 69, 9, true);
            Arrow(pen, 100, Main, false);
            return;
        }

        // A stamp over the pipe.
        pen.Part(54, 2, 12, 8, DevicePalettes.HandleRed, DevicePalettes.HandleRedLight);
        pen.Rect(58, 10, 4, 8, DevicePalettes.Steel);
        pen.Part(50, 17, 20, 5, DevicePalettes.SteelDark, DevicePalettes.Steel);
        Arrow(pen, 40, Main, false);
        Parcel(pen, 88, Main - 4, true);
    }

    private static void Parcel(DevicePen pen, float x, float y, bool tagged)
    {
        pen.Part(x, y, 14, 9, DevicePalettes.Copper, DevicePalettes.CopperLight);
        pen.Rect(x + 6, y + 1, 2, 7, DevicePalettes.CopperDark);
        if (tagged)
            Tag(pen, x + 8, y + 3);
    }

    private static void Tag(DevicePen pen, float x, float y)
    {
        pen.Rect(x, y, 11, 6, DevicePalettes.Outline);
        pen.Rect(x + 1, y + 1, 9, 4, DevicePalettes.Paper);
        pen.Rect(x + 2, y + 2, 1, 1, DevicePalettes.HandleRed);
        pen.Rect(x + 4, y + 2, 5, 1, DevicePalettes.InkDim);
    }

    private static void Arrow(DevicePen pen, float x, float y, bool up)
    {
        for (var i = 0; i < 4; i++)
        {
            if (up)
                pen.Rect(x - i - 1, y + i, 2 * i + 2, 1, DevicePalettes.Paper);
            else
                pen.Rect(x - i, y - i - 1, 1, 2 * i + 2, DevicePalettes.Paper);
        }
    }
}
