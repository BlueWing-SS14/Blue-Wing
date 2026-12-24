// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Phone;

/// <summary>
///     The page of a telephone pad: held by a metal clip, with a line down the page that the numbers stand behind.
/// </summary>
public sealed class PhonePad : PanelContainer
{
    /// <summary>Height of a line of the pad.</summary>
    public const float Line = 26;

    /// <summary>Width of the column with the numbers.</summary>
    public const float Numbers = 58;

    public PhonePad()
    {
        AddStyleClass(DeviceClass.Sheet);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);
        var fold = width - Numbers / DevicePen.Cell - 13;
        pen.Rect(fold, 14, 1, height - 16, DevicePalettes.InkRed.WithAlpha(0.45f));
        pen.Rect(fold + 2, 14, 1, height - 16, DevicePalettes.InkRed.WithAlpha(0.25f));

        // The clip and the dent it has made in the paper.
        var middle = MathF.Floor(width / 2);
        pen.Rect(middle - 24, 9, 48, 1, DevicePalettes.InkDim.WithAlpha(0.35f));
        pen.Part(middle - 22, -2, 44, 10, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Rect(middle - 20, 5, 40, 1, DevicePalettes.Outline);
        pen.Part(middle - 10, -4, 20, 7, DevicePalettes.Steel, DevicePalettes.Paper);
        pen.Rect(middle - 18, 1, 2, 2, DevicePalettes.Outline);
        pen.Rect(middle + 16, 1, 2, 2, DevicePalettes.Outline);
    }
}

/// <summary>
///     The rest of the page under the last number, ruled like the lines above it.
/// </summary>
public sealed class PhonePadLines : Control
{
    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        for (var y = PhonePad.Line; y < Height; y += PhonePad.Line)
        {
            handle.DrawRect(UIBox2.FromDimensions(0, MathF.Round((y - 1) * UIScale), PixelWidth, MathF.Max(1, MathF.Round(UIScale))), DevicePalettes.InkDim.WithAlpha(0.35f));
        }
    }
}
