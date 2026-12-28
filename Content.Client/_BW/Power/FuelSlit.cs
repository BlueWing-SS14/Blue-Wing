// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Power;

/// <summary>
///     A narrow window that shows how much is left of the sheet the generator burns now.
/// </summary>
public sealed class FuelSlit : Control
{
    /// <summary>From 0 to 1.</summary>
    public float Level;

    public Color Sheet = DevicePalettes.Steel;

    public FuelSlit()
    {
        SetSize = new Vector2(76, 24);
        HorizontalAlignment = HAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        pen.Rect(0, 0, 38, 9, DevicePalettes.Outline);
        pen.Rect(1, 1, 36, 7, DevicePalettes.Well);
        var width = MathF.Ceiling(Math.Clamp(Level, 0, 1) * 36);
        pen.Rect(1, 2, width, 5, Sheet);
        pen.Rect(1, 2, width, 1, DevicePalettes.Paper.WithAlpha(0.35f));
        for (var i = 0; i <= 4; i++)
        {
            pen.Rect(1 + i * 9 - (i == 4 ? 1 : 0), 10, 1, 2, DevicePalettes.TextDim);
        }
    }
}
