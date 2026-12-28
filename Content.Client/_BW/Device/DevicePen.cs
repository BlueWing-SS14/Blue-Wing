// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;

namespace Content.Client._BW.Device;

/// <summary>
///     Draws moving parts in the same squares the textures are made of. All sizes are in squares, and neighbours never
///     have a gap between them, whatever the scale of the interface is.
/// </summary>
/// <param name="scale">Scale of the interface, letters follow it.</param>
/// <param name="cell">Side of a square in real pixels.</param>
public readonly struct DevicePen(DrawingHandleScreen handle, float scale, float cell)
{
    /// <summary>Side of a square in virtual pixels.</summary>
    public const float Cell = 2;

    public DevicePen(DrawingHandleScreen handle, float scale) : this(handle, scale, Cell * scale)
    {
    }

    /// <summary>
    ///     A pen whose squares all take the same whole number of pixels. At a scale like 75 % squares of an ordinary one
    ///     are a pixel here and two pixels there. A control drawn with it has to be measured by <see cref="Fit"/>.
    /// </summary>
    public static DevicePen Whole(DrawingHandleScreen handle, float scale)
    {
        return new DevicePen(handle, scale, WholeCell(scale));
    }

    /// <summary>Side of a square of <see cref="Whole"/> in real pixels.</summary>
    public static float WholeCell(float scale)
    {
        return Math.Max(1, MathF.Floor(Cell * scale + 0.6f));
    }

    /// <summary>
    ///     What so many whole squares take in virtual pixels.
    /// </summary>
    public static Vector2 Fit(float width, float height, float scale)
    {
        return new Vector2(width, height) * WholeCell(scale) / scale;
    }

    /// <summary>How many squares fit into a length in virtual pixels.</summary>
    public float Cells(float length)
    {
        return MathF.Floor(length * scale / cell + 0.01f);
    }

    private float Snap(float value)
    {
        return MathF.Round(value * cell);
    }

    private UIBox2 Box(float x, float y, float width, float height)
    {
        return new UIBox2(Snap(x), Snap(y), Snap(x + width), Snap(y + height));
    }

    public void Rect(float x, float y, float width, float height, Color color)
    {
        if (width > 0 && height > 0)
            handle.DrawRect(Box(x, y, width, height), color);
    }

    /// <summary>
    ///     A flat part with a dark outline, lit from above.
    /// </summary>
    public void Part(float x, float y, float width, float height, Color color, Color light)
    {
        Rect(x, y, width, height, DevicePalettes.Outline);
        Rect(x + 1, y + 1, width - 2, height - 2, color);
        Rect(x + 1, y + 1, width - 2, 1, light);
    }

    /// <summary>
    ///     A filled circle with its middle at a point.
    /// </summary>
    public void Disc(float x, float y, float radius, Color color)
    {
        for (var row = -MathF.Floor(radius); row <= radius; row++)
        {
            var half = MathF.Round(MathF.Sqrt((radius + 0.5f) * (radius + 0.5f) - row * row));
            Rect(x - half, y + row, half * 2, 1, color);
        }
    }

    /// <summary>
    ///     A round flat part with a dark outline.
    /// </summary>
    public void RoundPart(float x, float y, float radius, Color color, Color light)
    {
        Disc(x, y, radius, DevicePalettes.Outline);
        Disc(x, y, radius - 1, light);
        Disc(x, y + 1, radius - 2, color);
    }

    /// <summary>
    ///     A stepped line of squares.
    /// </summary>
    public void Line(Vector2 from, Vector2 to, float width, Color color)
    {
        var way = to - from;
        var steps = Math.Max(1, (int) MathF.Ceiling(Math.Max(MathF.Abs(way.X), MathF.Abs(way.Y))));
        for (var i = 0; i <= steps; i++)
        {
            var at = from + way * i / steps;
            Rect(MathF.Round(at.X - width / 2), MathF.Round(at.Y - width / 2), width, width, color);
        }
    }

    public void Texture(Texture texture, float x, float y, Color? color = null)
    {
        handle.DrawTextureRect(texture, Box(x, y, texture.Width / Cell, texture.Height / Cell), color);
    }

    /// <summary>
    ///     A texture pulled to a size, for the slices that pipes and bars are made of.
    /// </summary>
    public void Stretch(Texture texture, float x, float y, float width, float height)
    {
        if (width > 0 && height > 0)
            handle.DrawTextureRect(texture, Box(x, y, width, height));
    }

    /// <summary>
    ///     A small arrow painted along a pipe, six squares long and six across.
    /// </summary>
    public void Arrow(float x, float y, Direction way, Color color)
    {
        switch (way)
        {
            case Direction.East:
                Rect(x, y - 1, 3, 2, color);
                Rect(x + 3, y - 3, 1, 6, color);
                Rect(x + 4, y - 2, 1, 4, color);
                Rect(x + 5, y - 1, 1, 2, color);
                break;
            case Direction.South:
                Rect(x - 1, y, 2, 3, color);
                Rect(x - 3, y + 3, 6, 1, color);
                Rect(x - 2, y + 4, 4, 1, color);
                Rect(x - 1, y + 5, 2, 1, color);
                break;
            case Direction.North:
                Rect(x - 1, y, 2, 1, color);
                Rect(x - 2, y + 1, 4, 1, color);
                Rect(x - 3, y + 2, 6, 1, color);
                Rect(x - 1, y + 3, 2, 3, color);
                break;
        }
    }

    /// <summary>
    ///     A coiled spring between two heights: the near side of every turn is bright, the far one is seen through it.
    /// </summary>
    public void Spring(float x, float top, float bottom, int half, int coils)
    {
        var pitch = (bottom - top - 2) / coils;
        var last = half * 2 - 1f;
        for (var i = 0; i < coils; i++)
        {
            for (var column = 0; column < half * 2; column++)
            {
                Rect(x - half + column, MathF.Round(top + pitch * (i + 1 - column / last / 2)), 1, 1, DevicePalettes.SteelDark);
            }
        }

        for (var i = 0; i < coils; i++)
        {
            for (var column = 0; column < half * 2; column++)
            {
                var y = MathF.Round(top + pitch * (i + column / last / 2));
                Rect(x - half + column, y, 1, 1, column < half ? DevicePalettes.Steel : DevicePalettes.TextFaint);
                Rect(x - half + column, y + 1, 1, 1, DevicePalettes.SteelDark);
            }
        }

        // The turns at both ends lie flat.
        Rect(x - half, top, half * 2, 1, DevicePalettes.Steel);
        Rect(x - half, bottom - 1, half * 2, 1, DevicePalettes.TextFaint);
    }

    /// <summary>
    ///     Text with its middle at a point.
    /// </summary>
    public void Text(Font font, string text, float x, float y, Color color)
    {
        var size = handle.GetDimensions(font, text, scale);
        handle.DrawString(font, new Vector2(Snap(x) - MathF.Round(size.X / 2), Snap(y) - MathF.Round(size.Y / 2)), text, scale, color);
    }

}
