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
using Robust.Shared.Input;
using Robust.Shared.Timing;

namespace Content.Client._BW.Phone;

/// <summary>
///     The dial of an old telephone. A digit counts as soon as it is clicked, the disc turns to the stop and back only
///     for show, so nobody has to wait for it.
/// </summary>
public sealed partial class PhoneDial : Control
{
    private const float Radius = 54;
    private const float HoleWay = 40;
    private const float HoleRadius = 8;

    /// <summary>Where the finger stops, clockwise from straight up.</summary>
    private const float Stop = 1.85f;
    private const float First = 1.05f;
    private const float Step = MathF.PI / 6;

    /// <summary>How long the disc takes there and back.</summary>
    private const float TurnTime = 0.45f;

    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private readonly Font _font;
    private int _hovered = -1;
    private int _turned;
    private float _left;

    /// <summary>Written on the card in the middle: the number of this phone.</summary>
    public string Card = string.Empty;

    public event Action<int>? OnDigit;

    public PhoneDial()
    {
        IoCManager.InjectDependencies(this);
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        MouseFilter = MouseFilterMode.Stop;
        SetSize = new Vector2(224, 224);
        HorizontalAlignment = HAlignment.Center;
    }

    private static Vector2 Way(float angle)
    {
        return new Vector2(MathF.Sin(angle), -MathF.Cos(angle));
    }

    private static float Angle(int digit)
    {
        return First - Step * (digit == 0 ? 9 : digit - 1);
    }

    private int DigitAt(Vector2 position)
    {
        var center = Size / 2;
        for (var digit = 0; digit <= 9; digit++)
        {
            if ((center + Way(Angle(digit)) * HoleWay * DevicePen.Cell - position).Length() <= (HoleRadius + 1) * DevicePen.Cell)
                return digit;
        }

        return -1;
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (args.Function != EngineKeyFunctions.UIClick || DigitAt(args.RelativePosition) is not (>= 0 and var digit))
            return;

        _turned = digit;
        _left = _config.GetCVar(CCVars.ReducedMotion) ? 0 : TurnTime;
        UserInterfaceManager.ClickSound();
        OnDigit?.Invoke(digit);
        args.Handle();
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);
        _hovered = DigitAt(args.RelativePosition);
    }

    protected override void MouseExited()
    {
        base.MouseExited();
        _hovered = -1;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        _left = Math.Max(0, _left - args.DeltaSeconds);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        const float middle = 56;
        var center = new Vector2(middle, middle);

        // The digits are printed on the plate under the disc.
        pen.RoundPart(middle, middle, Radius, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Disc(middle, middle, 50, DevicePalettes.Outline);
        pen.Disc(middle, middle, 49, DevicePalettes.Bakelite);

        var way = 1 - MathF.Abs(_left / TurnTime * 2 - 1);
        var turn = way * (Stop - Angle(_turned));
        for (var digit = 0; digit <= 9; digit++)
        {
            var hole = center + Way(Angle(digit) + turn) * HoleWay;
            var light = turn == 0 && _hovered == digit;
            pen.Disc(MathF.Round(hole.X), MathF.Round(hole.Y), HoleRadius, DevicePalettes.Outline);
            pen.Disc(MathF.Round(hole.X), MathF.Round(hole.Y), HoleRadius - 1, light ? DevicePalettes.Paper : DevicePalettes.Steel);
            if (turn == 0)
                pen.Text(_font, digit.ToString(), MathF.Round(hole.X), MathF.Round(hole.Y) + 1, DevicePalettes.Ink);
        }

        // The finger stop reaches from the rim over the disc.
        var stop = Way(Stop);
        pen.Line(center + stop * 33, center + stop * 53, 4, DevicePalettes.Outline);
        pen.Line(center + stop * 34, center + stop * 52, 2, DevicePalettes.Paper);

        pen.RoundPart(middle, middle, 23, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Disc(middle, middle, 19, DevicePalettes.Outline);
        pen.Disc(middle, middle, 18, DevicePalettes.Paper);
        pen.Rect(middle - 12, middle + 6, 24, 1, DevicePalettes.HandleRed);
        pen.Text(_font, Card, middle, middle + 1, DevicePalettes.Ink);
    }
}
