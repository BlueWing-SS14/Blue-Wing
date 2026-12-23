// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Fridge;

/// <summary>
///     The inside of a fridge: things stand in rows, and every row has a wire shelf under it. Empty shelves go on down to
///     the bottom.
/// </summary>
public sealed class FridgeShelves : Container
{
    public const float CellWidth = 104;
    public const float CellHeight = 124;

    /// <summary>From the top of a cell to its shelf.</summary>
    public const float ShelfTop = 76;

    private readonly Texture _wall;
    private readonly Texture _shelf;

    public FridgeShelves()
    {
        var cache = IoCManager.Resolve<IResourceCache>();
        _wall = cache.GetTexture(DeviceStylesheet.DeviceRoot / "cold_wall.png");
        _shelf = cache.GetTexture(DeviceStylesheet.DeviceRoot / "shelf.png");
    }

    private static int Columns(float width) => Math.Max(1, (int) (width / CellWidth));

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        var count = 0;
        foreach (var child in Children)
        {
            if (!child.Visible)
                continue;

            child.Measure(new Vector2(CellWidth, CellHeight));
            count++;
        }

        var columns = float.IsFinite(availableSize.X) ? Columns(availableSize.X) : Math.Max(1, count);
        return new Vector2(CellWidth, (count + columns - 1) / columns * CellHeight);
    }

    protected override Vector2 ArrangeOverride(Vector2 finalSize)
    {
        var columns = Columns(finalSize.X);
        // What is left of the width is shared by the sides.
        var left = MathF.Floor((finalSize.X - columns * CellWidth) / 2);
        var i = 0;
        foreach (var child in Children)
        {
            if (!child.Visible)
                continue;

            var at = new Vector2(left + i % columns * CellWidth, i / columns * CellHeight);
            child.Arrange(UIBox2.FromDimensions(at, new Vector2(CellWidth, CellHeight)));
            i++;
        }

        return finalSize;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var scale = UIScale;
        for (var y = 0f; y < Height; y += _wall.Height)
        {
            for (var x = 0f; x < Width; x += _wall.Width)
            {
                handle.DrawTextureRect(_wall, UIBox2.FromDimensions(new Vector2(x, y) * scale, _wall.Size * scale));
            }
        }

        for (var y = ShelfTop; y < Height; y += CellHeight)
        {
            for (var x = 0f; x < Width; x += _shelf.Width)
            {
                handle.DrawTextureRect(_shelf, UIBox2.FromDimensions(new Vector2(x, y) * scale, _shelf.Size * scale));
            }

            // The shade under a shelf.
            handle.DrawRect(UIBox2.FromDimensions(0, (y + _shelf.Height) * scale, PixelWidth, 6 * scale), DevicePalettes.Well.WithAlpha(0.35f));
        }
    }
}
