// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Fridge;

/// <summary>
///     A plan of the fridge on its display: rows with letters, columns with numbers, a line under every row for a shelf.
///     A thing keeps its place when a search hides the others.
/// </summary>
public sealed class FridgeShelves : Container
{
    public const float CellWidth = 104;
    public const float CellHeight = 124;

    /// <summary>From the top of a cell to its shelf.</summary>
    public const float ShelfTop = 82;

    private const float Letters = 20;
    private const float Numbers = 18;

    private readonly Font _font;

    public FridgeShelves()
    {
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
    }

    /// <summary>The address of a place, like B3.</summary>
    public string GetCode(int index)
    {
        var columns = Columns(Width);
        return $"{Letter(index / columns)}{index % columns + 1}";
    }

    public int ColumnCount => Columns(Width);

    /// <summary>The place under the pointer, its row and column are marked. -1 for none.</summary>
    public int Chosen { get; set; } = -1;

    public static string Letter(int row)
    {
        // Past Z it goes AA, AB and so on.
        var letter = ((char) ('A' + row % 26)).ToString();
        return row < 26 ? letter : Letter(row / 26 - 1) + letter;
    }

    private static int Columns(float width) => Math.Max(1, (int) ((width - Letters) / CellWidth));

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        var last = -1;
        var i = 0;
        foreach (var child in Children)
        {
            if (child.Visible)
            {
                child.Measure(new Vector2(CellWidth, CellHeight));
                last = i;
            }

            i++;
        }

        var columns = float.IsFinite(availableSize.X) ? Columns(availableSize.X) : Math.Max(1, last + 1);
        return new Vector2(CellWidth + Letters, Numbers + (last + columns) / columns * CellHeight);
    }

    protected override Vector2 ArrangeOverride(Vector2 finalSize)
    {
        var columns = Columns(finalSize.X);
        var i = 0;
        foreach (var child in Children)
        {
            if (child.Visible)
            {
                var at = new Vector2(Letters + i % columns * CellWidth, Numbers + i / columns * CellHeight);
                child.Arrange(UIBox2.FromDimensions(at, new Vector2(CellWidth, CellHeight)));
            }

            i++;
        }

        return finalSize;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var columns = Columns(Width);
        for (var column = 0; column < columns; column++)
        {
            Address(pen, $"{column + 1}", (Letters + (column + 0.5f) * CellWidth) / DevicePen.Cell, Numbers / 2 / DevicePen.Cell, Chosen >= 0 && column == Chosen % columns);
        }

        var width = columns * CellWidth / DevicePen.Cell;
        for (var row = 0; Numbers + row * CellHeight + ShelfTop < Height; row++)
        {
            var y = (Numbers + row * CellHeight + ShelfTop) / DevicePen.Cell;
            Address(pen, Letter(row), 4, y - 22, Chosen >= 0 && row == Chosen / columns);
            pen.Rect(Letters / DevicePen.Cell, y, width, 1, DevicePalettes.PhosphorDim);
        }
    }

    private void Address(DevicePen pen, string text, float x, float y, bool marked)
    {
        if (marked)
            pen.Rect(x - 4, y - 4, 9, 9, DevicePalettes.Phosphor);
        pen.Text(_font, text, x, y, marked ? DevicePalettes.Screen : DevicePalettes.PhosphorSoft);
    }
}
