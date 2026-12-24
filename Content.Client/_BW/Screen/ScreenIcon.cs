// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Screen;

/// <summary>
///     Small pictures of what a key or a part of the screen is about.
/// </summary>
public sealed class ScreenIcon : Control
{
    public enum Sign : byte
    {
        Door,
        Gear,
        Drop,
        Knife,
        Beaker,
        Disk,
        Bolt,
        Blades,
    }

    private static readonly Dictionary<Sign, string[]> Pictures = new()
    {
        [Sign.Door] =
        [
            "#######...",
            "#.....##..",
            "#.....#.#.",
            "#.....#..#",
            "#.....#..#",
            "#.....#.##",
            "#.....#..#",
            "#######..#",
            ".......#.#",
            "........##",
        ],
        [Sign.Gear] =
        [
            "....##....",
            ".#.####.#.",
            "..######..",
            ".###..###.",
            "###....###",
            "###....###",
            ".###..###.",
            "..######..",
            ".#.####.#.",
            "....##....",
        ],
        [Sign.Drop] =
        [
            "....##....",
            "....##....",
            "...####...",
            "..######..",
            "..######..",
            ".########.",
            ".##.#####.",
            ".##.#####.",
            "..##.###..",
            "...####...",
        ],
        [Sign.Knife] =
        [
            ".......##.",
            "......###.",
            ".....####.",
            "....####..",
            "...####...",
            "..####....",
            "..###.....",
            ".##.......",
            "###.......",
            "##........",
        ],
        [Sign.Beaker] =
        [
            "##########",
            ".#......#.",
            ".#....###.",
            ".#......#.",
            ".#....###.",
            ".########.",
            ".########.",
            ".########.",
            ".########.",
            "..######..",
        ],
        [Sign.Disk] =
        [
            "#########.",
            "##.....###",
            "##..##.###",
            "##.....###",
            "##########",
            "##########",
            "##......##",
            "##......##",
            "##......##",
            "##########",
        ],
        [Sign.Blades] =
        [
            "##......##",
            ".##....##.",
            "..##..##..",
            "...####...",
            "....##....",
            "....##....",
            "...####...",
            "..##..##..",
            ".##....##.",
            "##......##",
        ],
        [Sign.Bolt] =
        [
            "..######..",
            "..######..",
            "..######..",
            "....##....",
            "....##....",
            "....##....",
            "....##....",
            "##########",
            ".#..##..#.",
            "#...##...#",
        ],
    };

    public Sign Kind { get; set; }

    /// <summary>Dark on light, for a thing that is in its place.</summary>
    public bool Reversed { get; set; }

    /// <summary>Null is the colour of the screen.</summary>
    public Color? Ink { get; set; }

    public ScreenIcon()
    {
        SetSize = new Vector2(20, 20);
        VerticalAlignment = VAlignment.Center;
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var color = Ink ?? DevicePalettes.Phosphor;
        if (Reversed)
        {
            pen.Rect(-2, -2, 14, 14, color);
            color = DevicePalettes.Screen;
        }

        var picture = Pictures[Kind];
        for (var y = 0; y < picture.Length; y++)
        {
            for (var x = 0; x < picture[y].Length; x++)
            {
                if (picture[y][x] == '#')
                    pen.Rect(x, y, 1, 1, color);
            }
        }
    }
}
