// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Screen;

/// <summary>
///     The chamber of an oven on its display: corners of the loading place and the tray that things stand on. What is
///     loaded goes inside.
/// </summary>
public sealed class OvenTray : Control
{
    private const int TrayWidth = 68;
    private const int TrayHeight = 14;

    /// <summary>Virtual pixels from the top of the thing to its lowest point, for it to stand on the tray.</summary>
    public float Bottom
    {
        get => _bottom;
        set
        {
            _bottom = value;
            InvalidateArrange();
        }
    }

    private float _bottom;

    protected override Vector2 ArrangeOverride(Vector2 finalSize)
    {
        var tray = finalSize.Y - (TrayHeight / 2f + 4) * DevicePen.Cell;
        foreach (var child in Children)
        {
            var size = child.DesiredSize;
            child.Arrange(UIBox2.FromDimensions(new Vector2((finalSize.X - size.X) / 2, tray - Bottom), size));
        }

        return finalSize;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = (int) (Width / DevicePen.Cell);
        var height = (int) (Height / DevicePen.Cell);
        foreach (var x in new[] { 0, width - 7 })
        {
            foreach (var y in new[] { 0, height - 1 })
            {
                pen.Rect(x, y, 7, 1, DevicePalettes.PhosphorSoft);
                pen.Rect(x == 0 ? 0 : width - 1, y == 0 ? 0 : height - 7, 1, 7, DevicePalettes.PhosphorSoft);
            }
        }

        // Flat, by lines of whole cells: the edge is lit, the plate is dim.
        var middle = width / 2;
        var top = height - TrayHeight - 4;
        for (var y = 0; y < TrayHeight; y++)
        {
            var half = Half(y);
            var next = Math.Min(Half(y - 1), Half(y + 1));
            var edge = Math.Max(2, half - next);
            pen.Rect(middle - half, top + y, half * 2, 1, DevicePalettes.PhosphorDim.WithAlpha(0.4f));
            pen.Rect(middle - half, top + y, Math.Min(edge, half), 1, DevicePalettes.PhosphorSoft);
            pen.Rect(middle + half - Math.Min(edge, half), top + y, Math.Min(edge, half), 1, DevicePalettes.PhosphorSoft);
        }
    }

    private static int Half(int y)
    {
        if (y is < 0 or >= TrayHeight)
            return 0;

        var part = (y + 0.5f) / TrayHeight * 2 - 1;
        return (int) MathF.Round(MathF.Sqrt(1 - part * part) * TrayWidth / 2);
    }
}
