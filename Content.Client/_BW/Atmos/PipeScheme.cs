// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Atmos;

public enum PipeSchemeKind : byte
{
    Pump,
    VolumePump,
    Mixer,
    Filter,
    Regulator,
}

/// <summary>
///     A cast drawing on the body of a pipe machine: what goes in, what comes out and what is done to it in between.
///     The gas always goes to the right.
/// </summary>
public sealed class PipeScheme : Control
{
    private readonly Font _font;
    private readonly string _in = Loc.GetString("bw-device-pipe-in");
    private readonly string _out = Loc.GetString("bw-device-pipe-out");
    private PipeSchemeKind _kind;

    public PipeSchemeKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            SetSize = value switch
            {
                PipeSchemeKind.Pump => new Vector2(132, 48),
                PipeSchemeKind.Regulator => new Vector2(76, 60),
                _ => new Vector2(132, 72),
            };
        }
    }

    /// <summary>The side pipe is on the other side of the machine.</summary>
    public bool Mirrored { get; set; }

    public PipeScheme()
    {
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        Kind = PipeSchemeKind.Pump;
        HorizontalAlignment = HAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = Width / DevicePen.Cell;
        switch (_kind)
        {
            case PipeSchemeKind.Pump:
                Pipe(pen, 0, 12, width);
                Arrow(pen, 9, 12);
                Arrow(pen, 53, 12);
                Ends(pen, 12, width);
                pen.RoundPart(33, 11, 11, DevicePalettes.SteelDark, DevicePalettes.Steel);
                for (var i = 0; i < 7; i++)
                {
                    pen.Rect(29 + i, 5 + i, 2, 14 - i * 2, DevicePalettes.Outline);
                }

                break;
            case PipeSchemeKind.VolumePump:
                Pipe(pen, 0, 18, width);
                Arrow(pen, 9, 18);
                Arrow(pen, 53, 18);
                Ends(pen, 18, width);
                pen.Part(21, 0, 24, 36, DevicePalettes.Bakelite, DevicePalettes.SteelDark);
                Gear(pen, 33, 12, 0);
                Gear(pen, 33, 23, 0.39f);
                // Both go forward on the outside.
                Turn(pen, 29, 3);
                Turn(pen, 29, 32);
                break;
            case PipeSchemeKind.Mixer:
                Side(pen, 29, true);
                Pipe(pen, 0, Main, width);
                Notches(pen, 5, Main - 3, 1, true);
                Notches(pen, 29, Mirrored ? 6 : 26, 2, false);
                Arrow(pen, 15, Main);
                Arrow(pen, 50, Main);
                pen.Part(26, Main - 6, 14, 12, DevicePalettes.SteelDark, DevicePalettes.Steel);
                pen.Rect(31, Main - 1, 4, 3, DevicePalettes.Outline);
                break;
            case PipeSchemeKind.Filter:
                Side(pen, 14, false);
                Pipe(pen, 0, Main, width);
                Arrow(pen, 4, Main);
                Arrow(pen, 50, Main);
                // The gauze.
                pen.Part(10, Main - 7, 16, 14, DevicePalettes.Bakelite, DevicePalettes.Steel);
                for (var y = 0; y < 10; y++)
                {
                    for (var x = y % 2; x < 12; x += 2)
                    {
                        pen.Rect(12 + x, Main - 5 + y, 1, 1, DevicePalettes.Steel);
                    }
                }

                break;
            case PipeSchemeKind.Regulator:
                Pipe(pen, 0, 21, width);
                Arrow(pen, 2, 21);
                Arrow(pen, 33, 21);
                // A valve with a spring on it.
                pen.Rect(18, 6, 2, 14, DevicePalettes.Steel);
                pen.Part(12, 0, 14, 4, DevicePalettes.Copper, DevicePalettes.CopperLight);
                for (var i = 0; i < 4; i++)
                {
                    pen.Rect(14 + i % 2, 5 + i * 2, 9, 1, DevicePalettes.Paper);
                }

                for (var i = 0; i < 10; i++)
                {
                    var half = 9 - i;
                    pen.Rect(9 + i, 21 - half, 1, half * 2, DevicePalettes.Copper);
                    pen.Rect(28 - i, 21 - half, 1, half * 2, DevicePalettes.Copper);
                    pen.Rect(9 + i, 21 - half, 1, 1, DevicePalettes.CopperLight);
                    pen.Rect(28 - i, 21 - half, 1, 1, DevicePalettes.CopperLight);
                }

                break;
        }
    }

    /// <summary>The line of the main pipe on the machines that have a side one.</summary>
    private float Main => Mirrored ? 26 : 10;

    private static void Pipe(DevicePen pen, float x, float y, float width)
    {
        pen.Rect(x, y - 4, width, 8, DevicePalettes.Outline);
        pen.Rect(x, y - 3, width, 6, DevicePalettes.SteelDark);
        pen.Rect(x, y - 3, width, 1, DevicePalettes.Steel);
        pen.Part(x, y - 6, 3, 12, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Part(x + width - 3, y - 6, 3, 12, DevicePalettes.SteelDark, DevicePalettes.Steel);
    }

    private void Side(DevicePen pen, float x, bool inside)
    {
        var top = Mirrored ? 0 : Main;
        var length = Mirrored ? Main : 36 - Main;
        pen.Rect(x, top, 8, length, DevicePalettes.Outline);
        pen.Rect(x + 1, top, 6, length, DevicePalettes.SteelDark);
        pen.Rect(x + 1, top, 1, length, DevicePalettes.Steel);
        pen.Part(x - 2, Mirrored ? 0 : 33, 12, 3, DevicePalettes.SteelDark, DevicePalettes.Steel);

        // An arrow along it.
        var down = Mirrored == inside;
        var at = Mirrored ? inside ? 11 : 9 : inside ? 20 : 23;
        for (var i = 0; i < 3; i++)
        {
            pen.Rect(x + 1 + i, at + (down ? i : 2 - i), 6 - i * 2, 1, DevicePalettes.Outline);
        }
    }

    private void Ends(DevicePen pen, float y, float width)
    {
        pen.Text(_font, _in, 9, y + 10, DevicePalettes.TextDim);
        pen.Text(_font, _out, width - 10, y + 10, DevicePalettes.TextDim);
    }

    private static void Arrow(DevicePen pen, float x, float y)
    {
        for (var i = 0; i < 3; i++)
        {
            pen.Rect(x + i, y - 3 + i, 2, 6 - i * 2, DevicePalettes.Outline);
        }
    }

    private static void Notches(DevicePen pen, float x, float y, int count, bool upright)
    {
        for (var i = 0; i < count; i++)
        {
            if (upright)
                pen.Rect(x + i * 3, y, 2, 6, DevicePalettes.CopperLight);
            else
                pen.Rect(x + 1, y + i * 3, 6, 2, DevicePalettes.CopperLight);
        }
    }

    private static void Gear(DevicePen pen, float x, float y, float turn)
    {
        for (var i = 0; i < 8; i++)
        {
            var angle = turn + i * MathF.Tau / 8;
            pen.Rect(MathF.Round(x + MathF.Cos(angle) * 6) - 1, MathF.Round(y + MathF.Sin(angle) * 6) - 1, 2, 2, DevicePalettes.Steel);
        }

        pen.Disc(x, y, 5, DevicePalettes.Steel);
        pen.Disc(x, y, 3, DevicePalettes.SteelDark);
        pen.Rect(x - 1, y - 1, 2, 2, DevicePalettes.Outline);
    }

    private static void Turn(DevicePen pen, float x, float y)
    {
        pen.Rect(x, y, 6, 1, DevicePalettes.Paper);
        pen.Rect(x + 5, y - 1, 1, 3, DevicePalettes.Paper);
        pen.Rect(x + 6, y, 2, 1, DevicePalettes.Paper);
    }
}

/// <summary>
///     The same notches that are on the pipe of a scheme, put next to whatever belongs to that pipe.
/// </summary>
public sealed class PipeNotch : Control
{
    public int Count { get; set; } = 1;

    public PipeNotch()
    {
        SetSize = new Vector2(20, 16);
        VerticalAlignment = VAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        pen.Part(0, 0, 10, 8, DevicePalettes.SteelDark, DevicePalettes.Steel);
        for (var i = 0; i < Count; i++)
        {
            pen.Rect(Count == 1 ? 4 : 2 + i * 4, 1, 2, 6, DevicePalettes.CopperLight);
        }
    }
}
