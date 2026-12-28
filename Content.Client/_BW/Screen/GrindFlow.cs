// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Screen;

/// <summary>
///     The way from the chamber to the glass, with a sign of what is done to things on it.
/// </summary>
public sealed class GrindFlow : Control
{
    public enum Work : byte
    {
        /// <summary>Nothing is chosen, the way is dim.</summary>
        None,
        Grind,
        Juice,
    }

    private static readonly string[] Blades =
    [
        "##.......##",
        ".##.....##.",
        "..##...##..",
        "...##.##...",
        "....###....",
        "....###....",
        "...##.##...",
        "..##...##..",
        ".##.....##.",
        "##.......##",
    ];

    private static readonly string[] Drop =
    [
        "....#....",
        "....#....",
        "...###...",
        "..#####..",
        ".#######.",
        ".#######.",
        ".##.####.",
        ".##.####.",
        "..##.##..",
        "...###...",
    ];

    public Work Program { get; set; }

    /// <summary>It is being done now, and is not only a choice.</summary>
    public bool Running { get; set; }

    public GrindFlow()
    {
        SetSize = new Vector2(72, 44);
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var color = Program == Work.None ? DevicePalettes.PhosphorDim : DevicePalettes.Phosphor;
        if (Program != Work.None)
        {
            var picture = Program == Work.Juice ? Drop : Blades;
            if (Running)
                pen.Rect(10, 0, 15, 14, color);
            ScreenFrame.Picture(pen, picture, 17 - picture[0].Length / 2, 2, Running ? DevicePalettes.Screen : color);
        }

        pen.Rect(2, 17, 26, 2, color);
        for (var i = 0; i < 5; i++)
        {
            pen.Rect(28 + i, 13 + i, 1, 10 - 2 * i, color);
        }
    }
}
