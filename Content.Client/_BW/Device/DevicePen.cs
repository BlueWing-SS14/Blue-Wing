// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;

namespace Content.Client._BW.Device;

/// <summary>
///     Draws moving parts in the same squares the textures are made of. All sizes are in squares, and neighbours never
///     have a gap between them, whatever the scale of the interface is.
/// </summary>
public readonly struct DevicePen(DrawingHandleScreen handle, float scale)
{
    /// <summary>Side of a square in virtual pixels.</summary>
    public const float Cell = 2;

    private float Snap(float value)
    {
        return MathF.Round(value * Cell * scale);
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
    ///     Text with its middle at a point.
    /// </summary>
    public void Text(Font font, string text, float x, float y, Color color)
    {
        var size = handle.GetDimensions(font, text, scale);
        handle.DrawString(font, new Vector2(Snap(x) - MathF.Round(size.X / 2), Snap(y) - MathF.Round(size.Y / 2)), text, scale, color);
    }

}
