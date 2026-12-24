// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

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
public sealed partial class PipeScheme : Control
{
    [Dependency] private IConfigurationManager _config = default!;

    private const float RodTravel = 5;

    private readonly Font _font;
    private readonly string _in = Loc.GetString("bw-device-pipe-in");
    private readonly string _out = Loc.GetString("bw-device-pipe-out");
    private readonly string _open = Loc.GetString("bw-device-valve-mark-open");
    private readonly string _shut = Loc.GetString("bw-device-valve-mark-shut");
    private PipeSchemeKind _kind;

    public PipeSchemeKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            SetSize = value switch
            {
                // The rod takes whatever is left up to the switch.
                PipeSchemeKind.Pump or PipeSchemeKind.VolumePump => new Vector2(132, float.NaN),
                // The pipe goes on to the gauges on both sides.
                PipeSchemeKind.Regulator => new Vector2(float.NaN, 104),
                _ => new Vector2(132, 72),
            };
            MinSize = value switch
            {
                PipeSchemeKind.Pump => new Vector2(132, 82),
                PipeSchemeKind.VolumePump => new Vector2(132, 104),
                PipeSchemeKind.Regulator => new Vector2(112, 104),
                _ => Vector2.Zero,
            };
            VerticalExpand = value is PipeSchemeKind.Pump or PipeSchemeKind.VolumePump;
            HorizontalExpand = value == PipeSchemeKind.Regulator;
            HorizontalAlignment = HorizontalExpand ? HAlignment.Stretch : HAlignment.Center;
        }
    }

    /// <summary>
    ///     Whether the machine works: the rod of a pump goes along with its switch, the stem of a valve is up.
    /// </summary>
    public bool Engaged;

    private float _position;
    private bool _drawn;

    /// <summary>The side pipe is on the other side of the machine.</summary>
    public bool Mirrored { get; set; }

    public PipeScheme()
    {
        IoCManager.InjectDependencies(this);
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        Kind = PipeSchemeKind.Pump;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var target = Engaged ? 1 : 0;
        _position = !_drawn || _config.GetCVar(CCVars.ReducedMotion)
            ? target
            : Math.Clamp(_position + Math.Sign(target - _position) * args.DeltaSeconds * 6, 0, 1);
        _drawn = true;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = Width / DevicePen.Cell;
        switch (_kind)
        {
            case PipeSchemeKind.Pump:
            {
                var y = MathF.Floor(Height / DevicePen.Cell) - 12;
                Rod(pen, y - 11);
                Pipe(pen, 0, y, width);
                Arrow(pen, 9, y);
                Arrow(pen, 53, y);
                Ends(pen, y, width);
                pen.RoundPart(33, y - 1, 11, DevicePalettes.SteelDark, DevicePalettes.Steel);
                for (var i = 0; i < 7; i++)
                {
                    pen.Rect(29 + i, y - 7 + i, 2, 14 - i * 2, DevicePalettes.Outline);
                }

                break;
            }
            case PipeSchemeKind.VolumePump:
            {
                var y = MathF.Floor(Height / DevicePen.Cell) - 18;
                Rod(pen, y - 18);
                Pipe(pen, 0, y, width);
                Arrow(pen, 9, y);
                Arrow(pen, 53, y);
                Ends(pen, y, width);
                pen.Part(21, y - 18, 24, 36, DevicePalettes.Bakelite, DevicePalettes.SteelDark);
                Gear(pen, 33, y - 6, 0);
                Gear(pen, 33, y + 5, 0.39f);
                // Both go forward on the outside.
                Turn(pen, 29, y - 15);
                Turn(pen, 29, y + 14);
                break;
            }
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
                Valve(pen, MathF.Floor(width / 2), 30, width);
                break;
        }
    }

    /// <summary>
    ///     The rod from the switch above to the machine: it is up together with the handle and drops when that is off.
    /// </summary>
    private void Rod(DevicePen pen, float end)
    {
        const float x = 33;
        var shift = MathF.Round((1 - _position) * RodTravel);

        // The slot it goes through is worn along its way.
        pen.Part(x - 10, 4, 20, RodTravel + 11, DevicePalettes.Key.PressedElement, DevicePalettes.SteelDark);
        pen.Rect(x - 5, 6, 10, RodTravel + 7, DevicePalettes.Outline);
        pen.Rect(x - 4, 7, 1, RodTravel + 5, DevicePalettes.Steel);
        pen.Rect(x + 3, 9, 1, RodTravel + 3, DevicePalettes.SteelDark);

        pen.Rect(x - 2, -4, 4, end + 5, DevicePalettes.Outline);
        pen.Rect(x - 1, -4, 2, end + 5, DevicePalettes.SteelDark);
        pen.Rect(x - 1, -4, 1, end + 5, DevicePalettes.Steel);

        // The collar with a pin, the part that is seen to move.
        pen.Part(x - 7, 6 + shift, 14, 6, DevicePalettes.Copper, DevicePalettes.CopperLight);
        pen.Rect(x - 1, 8 + shift, 2, 2, DevicePalettes.Outline);
        // Where it stands when the machine works.
        pen.Rect(x + 11, 8, 4, 1, _position > 0.5f ? DevicePalettes.Paper : DevicePalettes.TextDim);
        pen.Rect(x + 11, 8 + RodTravel, 2, 1, _position > 0.5f ? DevicePalettes.TextDim : DevicePalettes.Paper);
    }

    /// <summary>
    ///     A spring valve on a pipe that ends in the gauges on both sides. The stem stands between two marks: at the lower
    ///     one the valve is shut, at the upper one it is open.
    /// </summary>
    private void Valve(DevicePen pen, float x, float y, float width)
    {
        const float travel = 6;
        Pipe(pen, 0, y, width);
        pen.Part(x - 22, y - 6, 6, 12, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Part(x + 16, y - 6, 6, 12, DevicePalettes.SteelDark, DevicePalettes.Steel);
        Arrow(pen, MathF.Floor((x - 22) / 2), y);
        Arrow(pen, MathF.Floor((x + 22 + width) / 2) - 2, y);

        var cap = 7 - MathF.Round(_position * travel);
        pen.Rect(x - 2, cap, 4, y - cap, DevicePalettes.Outline);
        pen.Rect(x - 1, cap, 2, y - cap, DevicePalettes.Steel);

        for (var i = 0; i < 12; i++)
        {
            var half = 11 - i;
            pen.Rect(x - 12 + i, y - half, 1, half * 2, DevicePalettes.Copper);
            pen.Rect(x + 11 - i, y - half, 1, half * 2, DevicePalettes.Copper);
            pen.Rect(x - 12 + i, y - half, 1, 1, DevicePalettes.CopperLight);
            pen.Rect(x + 11 - i, y - half, 1, 1, DevicePalettes.CopperLight);
        }

        // The spring between the cap and the seat, tight when the valve is shut.
        const float seat = 21;
        pen.Part(x - 7, seat, 14, 4, DevicePalettes.SteelDark, DevicePalettes.Steel);
        for (var i = 0; i < 4; i++)
        {
            pen.Rect(x - 5 + i % 2, MathF.Round(MathHelper.Lerp(cap + 5, seat - 1, i / 3.5f)), 9, 1, DevicePalettes.Paper);
        }

        pen.Part(x - 8, cap, 16, 4, DevicePalettes.Copper, DevicePalettes.CopperLight);

        // The marks and what they mean.
        pen.Rect(x + 10, 3, 6, 1, DevicePalettes.Paper);
        pen.Rect(x + 10, 3 + travel, 6, 1, DevicePalettes.Paper);
        pen.Text(_font, _open, x + 21, 2, _position > 0.5f ? DevicePalettes.Paper : DevicePalettes.TextDim);
        pen.Text(_font, _shut, x + 21, 3 + travel + 2, _position > 0.5f ? DevicePalettes.TextDim : DevicePalettes.Paper);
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
        Draw(pen, 0, 0, Count);
    }

    public static void Draw(DevicePen pen, float x, float y, int count)
    {
        pen.Part(x, y, 10, 8, DevicePalettes.SteelDark, DevicePalettes.Steel);
        for (var i = 0; i < count; i++)
        {
            pen.Rect(x + (count == 1 ? 4 : 2 + i * 4), y + 1, 2, 6, DevicePalettes.CopperLight);
        }
    }
}
