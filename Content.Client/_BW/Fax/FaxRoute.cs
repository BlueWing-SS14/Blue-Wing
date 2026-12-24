// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Fax;

/// <summary>
///     Where the sheet goes, drawn on the display: from the document to the other machine or to the paper tray. The line
///     is broken at the end that something is missing from.
/// </summary>
public sealed class FaxRoute : Control
{
    private static readonly string[] Sheet =
    [
        "########....",
        "#......##...",
        "#......#.#..",
        "#......####.",
        "#.........#.",
        "#.######..#.",
        "#.........#.",
        "#.######..#.",
        "#.........#.",
        "#.####....#.",
        "#.........#.",
        "###########.",
    ];

    private static readonly string[] Machine =
    [
        "...########.....",
        "...#......#.....",
        "...#.####.#.....",
        "...#......#.....",
        "################",
        "#..............#",
        "#.##########...#",
        "#...........##.#",
        "#.##########...#",
        "#..............#",
        "################",
        "................",
    ];

    private static readonly string[] Tray =
    [
        "................",
        "...##########...",
        "...#........#...",
        "...#.######.#...",
        "...#........#...",
        "...#.####...#...",
        "...#........#...",
        "##.#........#.##",
        "#..............#",
        "#..............#",
        "################",
        "................",
    ];

    public bool HasSheet { get; set; }
    public bool HasTarget { get; set; }

    /// <summary>A copy comes out into the tray of the same machine.</summary>
    public bool Copy { get; set; }

    /// <summary>Everything is there, but the machine is not ready yet.</summary>
    public bool Waiting { get; set; }

    public FaxRoute()
    {
        SetHeight = 28;
        HorizontalExpand = true;
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var target = HasTarget || Copy;
        Picture(pen, Sheet, 0, HasSheet ? DevicePalettes.Phosphor : DevicePalettes.Rust);
        Picture(pen, Copy ? Tray : Machine, width - 16, target ? DevicePalettes.Phosphor : DevicePalettes.Rust);

        var from = 16f;
        var to = width - 22;
        var ready = HasSheet && target;
        var color = ready && !Waiting ? DevicePalettes.Phosphor : DevicePalettes.PhosphorDim;
        for (var x = from; x < to - 4; x += 6)
        {
            pen.Rect(x, 6, Math.Min(4, to - x), 2, color);
        }

        for (var i = 0; i < 5; i++)
        {
            pen.Rect(to - 4 + i, 2 + i, 1, 10 - 2 * i, color);
        }

        // The break is next to what is missing.
        if (!HasSheet)
            Cross(pen, from + 6);
        if (!target)
            Cross(pen, to - 18);
    }

    private static void Cross(DevicePen pen, float left)
    {
        pen.Rect(left - 2, 2, 13, 10, DevicePalettes.Screen);
        for (var i = 0; i < 8; i++)
        {
            pen.Rect(left + i, 3 + i, 2, 1, DevicePalettes.Rust);
            pen.Rect(left + 7 - i, 3 + i, 2, 1, DevicePalettes.Rust);
        }
    }

    private static void Picture(DevicePen pen, string[] picture, float left, Color color)
    {
        for (var y = 0; y < picture.Length; y++)
        {
            for (var x = 0; x < picture[y].Length; x++)
            {
                if (picture[y][x] == '#')
                    pen.Rect(left + x, 1 + y, 1, 1, color);
            }
        }
    }
}
