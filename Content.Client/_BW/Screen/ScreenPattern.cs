// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Screen;

/// <summary>
///     Hatching for a screen of one colour: parts of a whole are told by how they are filled.
/// </summary>
public static class ScreenPattern
{
    public const int Count = 8;

    private static bool Lit(int pattern, int x, int y)
    {
        return pattern switch
        {
            0 => true,
            1 => (x + y) % 2 == 0,
            2 => x % 3 != 2,
            3 => y % 2 == 0,
            4 => (x + y) % 4 < 2,
            5 => x % 4 == 0 || y % 3 == 0,
            6 => x % 3 == 0 && y % 2 == 0,
            _ => (x - y % 4 + 4) % 4 == 0,
        };
    }

    /// <summary>
    ///     Fills a part of the screen, in squares of two virtual pixels.
    /// </summary>
    public static void Fill(DrawingHandleScreen handle, float scale, int left, int top, int width, int height, int pattern, Color color)
    {
        pattern = Math.Abs(pattern) % Count;
        for (var y = 0; y < height; y++)
        {
            var start = -1;
            for (var x = 0; x <= width; x++)
            {
                var lit = x < width && Lit(pattern, x, y);
                if (lit && start < 0)
                    start = x;
                if (lit || start < 0)
                    continue;

                handle.DrawRect(new UIBox2(
                    MathF.Round((left + start) * 2 * scale),
                    MathF.Round((top + y) * 2 * scale),
                    MathF.Round((left + x) * 2 * scale),
                    MathF.Round((top + y + 1) * 2 * scale)), color);
                start = -1;
            }
        }
    }
}

/// <summary>
///     What a mixture is made of, as one bar cut into parts by their shares.
/// </summary>
public sealed class ScreenMixBar : Control
{
    private readonly List<(int Pattern, float Share)> _parts = new();

    public ScreenMixBar()
    {
        MinHeight = 18;
        HorizontalExpand = true;
    }

    public void SetParts(IEnumerable<(int Pattern, float Share)> parts)
    {
        _parts.Clear();
        _parts.AddRange(parts);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var width = (int) (Width / 2);
        var height = (int) (Height / 2);
        handle.DrawRect(PixelSizeBox, DevicePalettes.PhosphorDim.WithAlpha(0.35f));

        var left = 0;
        var shown = 0f;
        foreach (var (pattern, share) in _parts)
        {
            if (!float.IsFinite(share) || share <= 0)
                continue;

            shown += share;
            // Even a trace takes a square, and there is a gap between the parts.
            var right = Math.Min(width, Math.Max(left + 2, (int) MathF.Round(shown * width)));
            ScreenPattern.Fill(handle, UIScale, left, 0, right - left - (right < width ? 1 : 0), height, pattern, DevicePalettes.Phosphor);
            left = right;
        }
    }
}

/// <summary>
///     The key to one part of a <see cref="ScreenMixBar"/>.
/// </summary>
public sealed class ScreenSwatch : Control
{
    public int Pattern;

    public ScreenSwatch()
    {
        SetSize = new Vector2(16, 12);
        VerticalAlignment = VAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);
        ScreenPattern.Fill(handle, UIScale, 0, 0, 8, 6, Pattern, DevicePalettes.Phosphor);
    }
}
