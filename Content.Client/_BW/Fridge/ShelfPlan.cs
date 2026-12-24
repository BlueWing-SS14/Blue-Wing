// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Fridge;

/// <summary>
///     Which places of the fridge are taken, a square for each, in the same rows and columns as on the shelves.
/// </summary>
public sealed class ShelfPlan : Control
{
    private const int Square = 6;
    private const int Step = 9;
    private const int Letters = 12;
    private const int LeastRows = 4;

    private readonly Font _font;
    private readonly List<bool> _places = new();

    public FridgeShelves? Shelves { get; set; }

    public ShelfPlan()
    {
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        HorizontalExpand = true;
        VerticalExpand = true;
        MouseFilter = MouseFilterMode.Ignore;
    }

    /// <param name="places">For every place that has a tag, whether there is anything in it.</param>
    public void Set(IEnumerable<bool> places)
    {
        _places.Clear();
        _places.AddRange(places);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (Shelves == null)
            return;

        var pen = new DevicePen(handle, UIScale);
        var columns = Shelves.ColumnCount;
        var fit = Math.Max(1, (int) (Height / DevicePen.Cell / Step));
        var rows = Math.Max(LeastRows, (_places.Count + columns - 1) / columns);
        // The last line tells about the rows that there is no room for.
        var shown = rows <= fit ? rows : fit - 1;
        for (var row = 0; row < shown; row++)
        {
            var y = row * Step;
            pen.Text(_font, FridgeShelves.Letter(row), 5, y + Square / 2f, DevicePalettes.Phosphor);
            for (var column = 0; column < columns; column++)
            {
                var place = row * columns + column;
                var x = Letters + column * Step;
                if (place < _places.Count && _places[place])
                    pen.Rect(x, y, Square, Square, DevicePalettes.Phosphor);
                else
                    Empty(pen, x, y);
            }
        }

        if (shown < rows)
            pen.Text(_font, Loc.GetString("bw-device-fridge-more", ("count", rows - shown)), Width / DevicePen.Cell / 2, shown * Step + Square / 2f, DevicePalettes.PhosphorSoft);
    }

    private static void Empty(DevicePen pen, float x, float y)
    {
        pen.Rect(x, y, Square, 1, DevicePalettes.PhosphorSoft);
        pen.Rect(x, y + Square - 1, Square, 1, DevicePalettes.PhosphorSoft);
        pen.Rect(x, y, 1, Square, DevicePalettes.PhosphorSoft);
        pen.Rect(x + Square - 1, y, 1, Square, DevicePalettes.PhosphorSoft);
    }
}
