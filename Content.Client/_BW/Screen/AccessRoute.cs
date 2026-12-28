// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Screen;

/// <summary>
///     What is plugged into an access configurator: a card, the tool itself and a device. The place of what is missing is
///     dashed, and so is the line to it.
/// </summary>
public sealed class AccessRoute : Control
{
    private static readonly string[] Card =
    [
        "################",
        "#..............#",
        "#.####..######.#",
        "#.####.........#",
        "#.####..####...#",
        "#.####.........#",
        "#.......######.#",
        "#.######.......#",
        "#..............#",
        "################",
    ];

    private static readonly string[] Tool =
    [
        "..############..",
        "..#..........#..",
        "..#.########.#..",
        "..#.########.#..",
        "..#..........#..",
        "..#.##.##.##.#..",
        "..#..........#..",
        "..#.##.##.##.#..",
        "..#..........#..",
        "..############..",
    ];

    private static readonly string[] Device =
    [
        "################",
        "#......##......#",
        "#......##......#",
        "#..##..##..##..#",
        "#..##..##..##..#",
        "#......##......#",
        "#......##......#",
        "#......##......#",
        "#......##......#",
        "################",
    ];

    private readonly Font _font;

    public bool HasCard { get; set; }
    public bool HasDevice { get; set; }

    /// <summary>The card does not let change this device.</summary>
    public bool Refused { get; set; }

    /// <summary>Some of the tools have their card inside for good, there is nothing to show then.</summary>
    public bool ShowCard { get; set; } = true;

    public AccessRoute()
    {
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        SetHeight = 44;
        HorizontalExpand = true;
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var middle = MathF.Floor(Width / DevicePen.Cell / 2);
        var side = MathF.Min(middle - 34, 100);
        if (ShowCard)
        {
            Node(pen, middle - side, Card, HasCard, "bw-device-access-card");
            Way(pen, middle - side + 14, middle - 14, HasCard, false);
        }

        Node(pen, middle, Tool, true, "bw-device-access-tool");
        Node(pen, middle + side, Device, HasDevice, "bw-device-access-device");
        Way(pen, middle + 14, middle + side - 14, HasDevice, Refused);
    }

    private void Node(DevicePen pen, float middle, string[] picture, bool there, string name)
    {
        var color = there ? DevicePalettes.Phosphor : DevicePalettes.PhosphorSoft;
        if (there)
            ScreenFrame.Picture(pen, picture, middle - 8, 0, color);
        else
            ScreenFrame.Draw(pen, middle - 8, 0, 16, 10, color, true);
        pen.Text(_font, Loc.GetString(name), middle, 16, color);
    }

    private static void Way(DevicePen pen, float from, float to, bool there, bool refused)
    {
        var color = refused ? DevicePalettes.Rust : there ? DevicePalettes.Phosphor : DevicePalettes.PhosphorDim;
        if (there)
            pen.Rect(from, 4, to - from - 4, 2, color);
        for (var x = from; !there && x < to - 6; x += 6)
        {
            pen.Rect(x, 4, 3, 2, color);
        }

        if (refused)
        {
            // A bar across: it is plugged in, but nothing goes through.
            pen.Rect(MathF.Round((from + to) / 2) - 1, 0, 2, 10, color);
            return;
        }

        for (var i = 0; i < 4; i++)
        {
            pen.Rect(to - 4 + i, 1 + i, 1, 8 - 2 * i, color);
        }
    }
}
