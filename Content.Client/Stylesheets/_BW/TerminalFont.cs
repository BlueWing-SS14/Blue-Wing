// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using System.Text;
using Robust.Client.Graphics;

namespace Content.Client.Stylesheets;

/// <summary>
///     The VGA font has pictures in place of control characters, and rich text draws the line breaks it goes over.
///     Leaves those out.
/// </summary>
public sealed class TerminalFont(Font font) : Font
{
    private static readonly CharMetrics Nothing = new(0, 0, 0, 0, 0);

    public override int GetAscent(float scale) => font.GetAscent(scale);
    public override int GetHeight(float scale) => font.GetHeight(scale);
    public override int GetDescent(float scale) => font.GetDescent(scale);
    public override int GetLineHeight(float scale) => font.GetLineHeight(scale);

    public override float DrawChar(DrawingHandleBase handle, Rune rune, Vector2 baseline, float scale, Color color, bool fallback = true)
    {
        return Rune.IsControl(rune) ? 0 : font.DrawChar(handle, rune, baseline, scale, color, fallback);
    }

    public override float DrawCharOutline(DrawingHandleBase handle, Rune rune, Vector2 baseline, float scale, TextOutline outline, bool fallback = true)
    {
        return Rune.IsControl(rune) ? 0 : font.DrawCharOutline(handle, rune, baseline, scale, outline, fallback);
    }

    public override CharMetrics? GetCharMetrics(Rune rune, float scale, bool fallback = true)
    {
        return Rune.IsControl(rune) ? Nothing : font.GetCharMetrics(rune, scale, fallback);
    }
}
