// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Client._BW.Screen;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Fax;

/// <summary>
///     Where the sheet goes, drawn on the display: from the document to the other machine or to the paper tray. The line
///     is not finished at the end that something is missing from, there is an empty place there instead of a picture.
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
        if (HasSheet)
            ScreenFrame.Picture(pen, Sheet, 0, 1, DevicePalettes.Phosphor);
        else
            ScreenFrame.Draw(pen, 0, 1, 12, 12, DevicePalettes.PhosphorSoft, true);
        if (target)
            ScreenFrame.Picture(pen, Copy ? Tray : Machine, width - 16, 1, DevicePalettes.Phosphor);
        else
            ScreenFrame.Draw(pen, width - 16, 1, 16, 12, DevicePalettes.PhosphorSoft, true);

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
    }
}
