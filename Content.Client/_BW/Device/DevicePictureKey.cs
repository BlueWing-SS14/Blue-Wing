// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Device;

/// <summary>
///     A big latching key with a picture on it, for intercoms and tape decks. When it is down, it stands lower in its frame and a painted
///     strip comes out above it.
/// </summary>
public sealed class DevicePictureKey : BaseButton
{
    public enum Sign : byte
    {
        Microphone,
        Speaker,
        Stop,
        Record,
        Play,
        Rewind,
    }

    private static readonly Dictionary<Sign, string[]> Pictures = new()
    {
        [Sign.Microphone] =
        [
            ".....####.....",
            "....######....",
            "....#.##.#....",
            "....######....",
            "....#.##.#....",
            "....######....",
            "..#.######.#..",
            "..#..####..#..",
            "..##......##..",
            "...########...",
            "......##......",
            "......##......",
            "....######....",
        ],
        [Sign.Speaker] =
        [
            "......#.......",
            ".....##...#...",
            "....###....#..",
            "#######..#..#.",
            "#######...#.#.",
            "#######...#.##",
            "#######...#.##",
            "#######...#.##",
            "#######...#.#.",
            "#######..#..#.",
            "....###....#..",
            ".....##...#...",
            "......#.......",
        ],
        [Sign.Stop] =
        [
            "..............",
            "..............",
            "..............",
            "...########...",
            "...########...",
            "...########...",
            "...########...",
            "...########...",
            "...########...",
            "...########...",
            "...########...",
        ],
        [Sign.Record] =
        [
            "..............",
            "..............",
            "..............",
            ".....####.....",
            "....######....",
            "...########...",
            "...########...",
            "...########...",
            "...########...",
            "....######....",
            ".....####.....",
        ],
        [Sign.Play] =
        [
            "..............",
            "..............",
            "....##........",
            "....####......",
            "....######....",
            "....########..",
            "....#########.",
            "....########..",
            "....######....",
            "....####......",
            "....##........",
        ],
        [Sign.Rewind] =
        [
            "..............",
            "..............",
            "..............",
            ".....#.....#..",
            "...###...###..",
            ".#####.#####..",
            "############..",
            ".#####.#####..",
            "...###...###..",
            ".....#.....#..",
            "..............",
        ],
    };

    private readonly Font _font;

    public Sign Picture { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>The paint on the strip.</summary>
    public Color Strip => Picture switch
    {
        Sign.Microphone or Sign.Record => DevicePalettes.Rust,
        Sign.Speaker or Sign.Play => DevicePalettes.Phosphor,
        _ => DevicePalettes.Paper,
    };

    public DevicePictureKey()
    {
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        ToggleMode = true;
        MouseFilter = MouseFilterMode.Stop;
        MinSize = new Vector2(120, 72);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);

        // The frame that the key goes into.
        pen.Rect(0, 0, width, height, DevicePalettes.Outline);
        pen.Rect(0, height - 1, width, 1, DevicePalettes.SteelDark);

        var down = Pressed || DrawMode == DrawModeEnum.Pressed;
        var top = down ? 6 : 2;
        if (Pressed)
            pen.Rect(3, 2, width - 6, 3, Disabled ? DevicePalettes.TextFaint : Strip);

        var paint = Disabled ? DevicePalettes.Key.DisabledElement : IsHovered ? DevicePalettes.Key.HoveredElement : DevicePalettes.Key.Element;
        var ink = Disabled ? DevicePalettes.TextFaint : DevicePalettes.Text;
        var sign = !Disabled && Picture == Sign.Record ? DevicePalettes.Rust : ink;
        pen.Rect(2, top, width - 4, height - top - 2, paint);
        if (!down)
        {
            pen.Rect(2, top, width - 4, 1, DevicePalettes.TextFaint);
            pen.Rect(2, height - 5, width - 4, 3, DevicePalettes.Key.PressedElement);
        }

        var picture = Pictures[Picture];
        var left = MathF.Floor((width - picture[0].Length) / 2);
        for (var y = 0; y < picture.Length; y++)
        {
            for (var x = 0; x < picture[y].Length; x++)
            {
                if (picture[y][x] == '#')
                    pen.Rect(left + x, top + 3 + y, 1, 1, sign);
            }
        }

        pen.Text(_font, Text, width / 2, top + 22, ink);
    }
}
