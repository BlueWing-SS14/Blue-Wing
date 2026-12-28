// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Content.Client._BW.Device;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Screen;

/// <summary>
///     A numbered place on a digital screen: a solid frame with what is in it, or a dashed one when it is free.
/// </summary>
public sealed class ScreenSlot : BoxContainer
{
    private readonly bool _free;

    public ScreenSlot(int number, Control? content)
    {
        _free = content == null;
        Orientation = LayoutOrientation.Horizontal;
        HorizontalExpand = true;
        MinHeight = 34;
        AddChild(new Label
        {
            Text = $"{number:00}",
            StyleClasses = { DeviceClass.ReadoutGreen },
            FontColorOverride = _free ? DevicePalettes.PhosphorSoft : null,
            VerticalAlignment = _free ? VAlignment.Center : VAlignment.Top,
            Margin = new Thickness(8, _free ? 0 : 10, 8, 0),
        });

        AddChild(content ?? new Label
        {
            Text = Loc.GetString("bw-device-slot-free"),
            StyleClasses = { DeviceClass.ReadoutGreen },
            FontColorOverride = DevicePalettes.PhosphorSoft,
        });
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        ScreenFrame.Draw(pen, 0, 0, MathF.Floor(Width / DevicePen.Cell), MathF.Floor(Height / DevicePen.Cell), DevicePalettes.PhosphorDim, _free);
    }
}

/// <summary>
///     Frames of a digital screen. A dashed one stands for something that is not there.
/// </summary>
public static class ScreenFrame
{
    public static void Draw(DevicePen pen, float left, float top, float width, float height, Color color, bool dashed)
    {
        if (!dashed)
        {
            pen.Rect(left, top, width, 1, color);
            pen.Rect(left, top + height - 1, width, 1, color);
            pen.Rect(left, top, 1, height, color);
            pen.Rect(left + width - 1, top, 1, height, color);
            return;
        }

        for (var x = 0f; x < width; x += 4)
        {
            pen.Rect(left + x, top, Math.Min(2, width - x), 1, color);
            pen.Rect(left + x, top + height - 1, Math.Min(2, width - x), 1, color);
        }

        for (var y = 0f; y < height; y += 4)
        {
            pen.Rect(left, top + y, 1, Math.Min(2, height - y), color);
            pen.Rect(left + width - 1, top + y, 1, Math.Min(2, height - y), color);
        }
    }

    /// <summary>Four corners around something that is aimed at.</summary>
    public static void Corners(DevicePen pen, float left, float top, float size, float arm, Color color)
    {
        var far = size - 1;
        foreach (var (x, y) in new[] { (0f, 0f), (far, 0f), (0f, far), (far, far) })
        {
            pen.Rect(left + (x > 0 ? size - arm : 0), top + y, arm, 1, color);
            pen.Rect(left + x, top + (y > 0 ? size - arm : 0), 1, arm, color);
        }
    }

    /// <summary>A small picture, where every # is a cell.</summary>
    public static void Picture(DevicePen pen, string[] picture, float left, float top, Color color)
    {
        for (var y = 0; y < picture.Length; y++)
        {
            for (var x = 0; x < picture[y].Length; x++)
            {
                if (picture[y][x] == '#')
                    pen.Rect(left + x, top + y, 1, 1, color);
            }
        }
    }
}
