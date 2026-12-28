// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Screen;

/// <summary>
///     An outline of the vessel in the machine, filled from the bottom with what is in it. Every substance has the pattern
///     it has in the list, the rest of the outline is the room that is left.
/// </summary>
public sealed class BeakerScheme : Control
{
    private const int Widest = 70;
    private const int Highest = 100;

    private readonly List<(int Pattern, float Share)> _parts = new();

    /// <summary>Without a vessel there is only a dashed place for it.</summary>
    public bool Installed { get; private set; }

    public BeakerScheme()
    {
        MinHeight = 80;
        HorizontalExpand = true;
        VerticalExpand = true;
        MouseFilter = MouseFilterMode.Ignore;
    }

    public void Clear()
    {
        Installed = false;
        _parts.Clear();
    }

    /// <param name="parts">Shares of the whole vessel, not of the mixture.</param>
    public void SetParts(IEnumerable<(int Pattern, float Share)> parts)
    {
        Installed = true;
        _parts.Clear();
        _parts.AddRange(parts);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = Math.Min(Widest, (int) (Width / DevicePen.Cell) - 8);
        var height = Math.Min(Highest, (int) (Height / DevicePen.Cell));
        if (width < 16 || height < 16)
            return;

        var left = (int) (Width / DevicePen.Cell - width) / 2;
        var top = (int) (Height / DevicePen.Cell - height) / 2;
        if (!Installed)
        {
            ScreenFrame.Draw(pen, left, top, width, height, DevicePalettes.PhosphorDim, true);
            return;
        }

        // The lip, the walls and the rounded bottom.
        var line = DevicePalettes.Phosphor;
        pen.Rect(left - 3, top, 5, 2, line);
        pen.Rect(left + width - 2, top, 5, 2, line);
        pen.Rect(left, top + 2, 2, height - 5, line);
        pen.Rect(left + width - 2, top + 2, 2, height - 5, line);
        pen.Rect(left + 1, top + height - 3, 2, 2, line);
        pen.Rect(left + width - 3, top + height - 3, 2, 2, line);
        pen.Rect(left + 3, top + height - 2, width - 6, 2, line);

        // Everything inside is kept off the walls by one cell.
        var inner = left + 3;
        var span = width - 6;
        var floor = top + height - 3;
        var room = height - 8;

        // Quarters of the vessel.
        for (var i = 1; i < 4; i++)
        {
            pen.Rect(inner, floor - room * i / 4, 5, 1, DevicePalettes.PhosphorDim);
        }

        var level = 0f;
        var bottom = floor;
        foreach (var (pattern, share) in _parts)
        {
            if (!float.IsFinite(share) || share <= 0)
                continue;

            // Even a trace is seen, and there is a gap between the parts.
            level = Math.Min(1, level + share);
            var up = Math.Max(floor - room, Math.Min(bottom - 2, floor - (int) MathF.Round(level * room)));
            if (up >= bottom)
                break;

            pen.Rect(inner, up, span, bottom - up, DevicePalettes.Screen);
            ScreenPattern.Fill(handle, UIScale, inner, up + 1, span, bottom - up - 1, pattern, DevicePalettes.Phosphor);
            bottom = up;
        }

        if (bottom < floor)
            pen.Rect(inner, bottom, span, 1, DevicePalettes.Phosphor);
    }
}
