// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Screen;

/// <summary>
///     A stock in its own pattern, as long as its share of the largest one beside it. Not a share of any capacity.
/// </summary>
public sealed class StockBar : Control
{
    // The first squares are the sample of the pattern, the bar starts behind it.
    private const int Sample = 8;
    private const int Rows = 5;

    public int Pattern;

    /// <summary>From 0 to 1, where 1 is the largest stock in the list.</summary>
    public float Level;

    public StockBar()
    {
        HorizontalExpand = true;
        SetHeight = Rows * DevicePen.Cell;
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = (int) (Width / DevicePen.Cell);
        const int start = Sample + 3;
        ScreenPattern.Fill(handle, UIScale, 0, 0, Sample, Rows, Pattern, DevicePalettes.Phosphor);
        pen.Rect(Sample + 1, 0, 1, Rows, DevicePalettes.PhosphorDim);
        if (width <= start)
            return;

        pen.Rect(start, Rows - 1, width - start, 1, DevicePalettes.PhosphorDim);
        if (!float.IsFinite(Level) || Level <= 0)
            return;

        // Even the last sheet is seen.
        var length = Math.Clamp((int) MathF.Round(Level * (width - start)), 1, width - start);
        ScreenPattern.Fill(handle, UIScale, start, 0, length, Rows, Pattern, DevicePalettes.Phosphor);
    }
}
