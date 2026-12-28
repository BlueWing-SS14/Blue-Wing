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

    /// <summary>How far above the switch stands, in virtual pixels.</summary>
    private const float Gap = 8;

    private readonly IResourceCache _cache;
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
            VerticalExpand = value is PipeSchemeKind.Pump or PipeSchemeKind.VolumePump;
            HorizontalExpand = value == PipeSchemeKind.Regulator;
            HorizontalAlignment = HorizontalExpand ? HAlignment.Stretch : HAlignment.Center;
            VerticalAlignment = VerticalExpand ? VAlignment.Stretch : VAlignment.Center;
            InvalidateMeasure();
        }
    }

    /// <summary>
    ///     Whether the valve is open, its cap is up then. Pumps show it by their switch.
    /// </summary>
    public bool Engaged;

    private float _position;
    private bool _drawn;

    /// <summary>The side pipe is on the other side of the machine.</summary>
    public bool Mirrored { get; set; }

    public PipeScheme()
    {
        IoCManager.InjectDependencies(this);
        _cache = IoCManager.Resolve<IResourceCache>();
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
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

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return _kind switch
        {
            // The cable takes whatever is left up to the switch.
            PipeSchemeKind.Pump => DevicePen.Fit(66, 44, UIScale),
            PipeSchemeKind.VolumePump => DevicePen.Fit(66, 54, UIScale),
            // The pipe goes on to the gauges on both sides.
            PipeSchemeKind.Regulator => DevicePen.Fit(66, 52, UIScale),
            _ => DevicePen.Fit(66, 36, UIScale),
        };
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = DevicePen.Whole(handle, UIScale);
        var width = pen.Cells(Width);
        var bottom = pen.Cells(Height);
        const float middle = 33;
        switch (_kind)
        {
            case PipeSchemeKind.Pump:
            {
                var y = bottom - 13;
                Cable(pen, middle, y - 17);
                Pipe(pen, y, width);
                pen.Texture(Get("pump"), middle - 16, y - 17);
                Ends(pen, y, width);
                break;
            }
            case PipeSchemeKind.VolumePump:
            {
                var y = bottom - 20;
                Cable(pen, middle, y - 20);
                Pipe(pen, y, width);
                pen.Texture(Get("gear_pump"), middle - 16, y - 20);
                Ends(pen, y, width);
                break;
            }
            case PipeSchemeKind.Mixer:
                Side(pen, middle, true);
                Pipe(pen, Main, width);
                pen.Texture(Get(Mirrored ? "tee_up" : "tee_down"), middle - 10, Main - 10);
                pen.Texture(Get("pipe_band"), 7, Main - 4);
                for (var i = 0; i < 2; i++)
                {
                    pen.Texture(Get("pipe_band_up"), middle - 4, (Mirrored ? 6 : 22) + i * 5);
                }

                pen.Arrow(14, Main, Direction.East, DevicePalettes.Stencil);
                pen.Arrow(50, Main, Direction.East, DevicePalettes.Stencil);
                break;
            case PipeSchemeKind.Filter:
                // Stands to the left, there is a lamp beside its branch.
                Side(pen, 18, false);
                Pipe(pen, Main, width);
                pen.Texture(Get(Mirrored ? "strainer_up" : "strainer_down"), 5, Main - 11);
                pen.Arrow(44, Main, Direction.East, DevicePalettes.Stencil);
                break;
            case PipeSchemeKind.Regulator:
                Valve(pen, MathF.Floor(width / 2), 34, width);
                break;
        }
    }

    private Texture Get(string name)
    {
        return _cache.GetTexture(DeviceStylesheet.DeviceRoot / $"{name}.png");
    }

    /// <summary>The cable in its tube, from the switch above to the motor.</summary>
    private void Cable(DevicePen pen, float x, float end)
    {
        var gap = pen.Cells(Gap);
        pen.Stretch(Get("conduit"), x - 3, -gap, 6, end + gap);
    }

    /// <summary>
    ///     A spring valve on a pipe that ends in the gauges on both sides. The cap stands between two marks: at the lower
    ///     one the valve is shut, at the upper one it is open.
    /// </summary>
    private void Valve(DevicePen pen, float x, float y, float width)
    {
        const float travel = 6;
        Pipe(pen, y, width);

        var cap = 7 - MathF.Round(_position * travel);
        pen.Stretch(Get("conduit"), x - 3, cap + 3, 6, y - 14 - cap);

        // Three turns, close together while the valve is shut.
        var pitch = (y - 14 - cap - 8) / 2;
        for (var i = 0; i < 3; i++)
        {
            pen.Texture(Get("spring_turn"), x - 7, MathF.Floor(cap + 6 + pitch * i));
        }

        pen.Texture(Get("valve"), x - 24, y - 32);
        pen.Texture(Get("valve_cap"), x - 10, cap);

        // The marks and what they mean.
        pen.Rect(x + 11, 3, 2, 1, DevicePalettes.Paper);
        pen.Rect(x + 11, 3 + travel, 2, 1, DevicePalettes.Paper);
        pen.Text(_font, _open, x + 23, 2, _position > 0.5f ? DevicePalettes.Paper : DevicePalettes.TextDim);
        pen.Text(_font, _shut, x + 23, 3 + travel + 2, _position > 0.5f ? DevicePalettes.TextDim : DevicePalettes.Paper);
    }

    /// <summary>The line of the main pipe on the machines that have a side one.</summary>
    private float Main => Mirrored ? 26 : 10;

    private void Pipe(DevicePen pen, float y, float width)
    {
        pen.Stretch(Get("pipe"), 0, y - 4, width, 8);
        pen.Texture(Get("pipe_flange"), 0, y - 6);
        pen.Texture(Get("pipe_flange"), width - 4, y - 6);
    }

    private void Side(DevicePen pen, float x, bool inside)
    {
        pen.Stretch(Get("pipe_up"), x - 4, Mirrored ? 0 : Main, 8, Mirrored ? Main : 36 - Main);
        pen.Texture(Get("pipe_flange_up"), x - 6, Mirrored ? 0 : 32);

        // The bands take the place of the arrow where the gas comes in.
        if (!inside)
            pen.Arrow(x, Mirrored ? 8 : 24, Mirrored ? Direction.North : Direction.South, DevicePalettes.Stencil);
    }

    private void Ends(DevicePen pen, float y, float width)
    {
        pen.Text(_font, _in, 7, y + 11, DevicePalettes.TextDim);
        pen.Text(_font, _out, width - 7, y + 11, DevicePalettes.TextDim);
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
        HorizontalAlignment = HAlignment.Center;
        VerticalAlignment = VAlignment.Center;
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return DevicePen.Fit(10, 8, UIScale);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = DevicePen.Whole(handle, UIScale);
        Draw(pen, 0, 0, Count);
    }

    public static void Draw(DevicePen pen, float x, float y, int count)
    {
        var cache = IoCManager.Resolve<IResourceCache>();
        pen.Stretch(cache.GetTexture(DeviceStylesheet.DeviceRoot / "pipe.png"), x, y, 10, 8);
        for (var i = 0; i < count; i++)
        {
            pen.Texture(cache.GetTexture(DeviceStylesheet.DeviceRoot / "pipe_band.png"), x + (count == 1 ? 3 : 1 + i * 5), y);
        }
    }
}
