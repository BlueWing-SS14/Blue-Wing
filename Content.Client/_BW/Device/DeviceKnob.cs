// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.Input;
using Robust.Shared.Timing;

namespace Content.Client._BW.Device;

/// <summary>
///     A knob that clicks from one whole number to the next. Turned by dragging round it, by a click on the scale or by
///     the wheel.
/// </summary>
public sealed partial class DeviceKnob : Control
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    /// <summary>Half of the turn, from straight up.</summary>
    private const float Sweep = 2.3f;

    private readonly Texture _knob;
    private readonly Font _font;
    private float _shown;
    private bool _drawn;
    private bool _dragged;
    private int _value;

    public int MinValue { get; set; }
    public int MaxValue { get; set; } = 10;

    /// <summary>Numbers are printed at every such value and at both ends.</summary>
    public int Step { get; set; } = 5;

    /// <summary>The end of the scale is marked red: the limit of the machine.</summary>
    public bool RedEnd { get; set; } = true;

    /// <summary>How far apart the clicks are.</summary>
    public int Click { get; set; } = 1;

    /// <summary>
    ///     Setting it raises no events and leaves the knob alone while somebody holds it.
    /// </summary>
    public int Value
    {
        get => _value;
        set
        {
            if (!_dragged)
                _value = Math.Clamp(value, MinValue, Math.Max(MinValue, MaxValue));
        }
    }

    /// <summary>The user has turned the knob.</summary>
    public event Action<int>? OnTurned;

    public DeviceKnob()
    {
        IoCManager.InjectDependencies(this);
        _knob = _cache.GetTexture(DeviceStylesheet.DeviceRoot / "knob.png");
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        MouseFilter = MouseFilterMode.Stop;
        SetSize = new Vector2(132, 116);
        HorizontalAlignment = HAlignment.Center;
    }

    private Vector2 Center => new(Width / 2, 60);

    private float Angle(float value)
    {
        return MathHelper.Lerp(-Sweep, Sweep, MaxValue > MinValue ? (value - MinValue) / (MaxValue - MinValue) : 0);
    }

    private void Turn(int value)
    {
        value = Math.Clamp(value, MinValue, MaxValue);
        if (value == _value)
            return;

        _value = value;
        UserInterfaceManager.ClickSound();
        OnTurned?.Invoke(value);
    }

    private void TurnTo(Vector2 position)
    {
        var way = position - Center;
        if (way.Length() < 6)
            return;

        var angle = Math.Clamp(MathF.Atan2(way.X, -way.Y), -Sweep, Sweep);
        Turn(MinValue + Click * (int) MathF.Round((MaxValue - MinValue) / (float) Click * (angle + Sweep) / (Sweep * 2)));
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (args.Function != EngineKeyFunctions.UIClick)
            return;

        _dragged = true;
        TurnTo(args.RelativePosition);
        args.Handle();
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);

        if (args.Function == EngineKeyFunctions.UIClick)
            _dragged = false;
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);

        if (_dragged)
            TurnTo(args.RelativePosition);
    }

    protected override void MouseWheel(GUIMouseWheelEventArgs args)
    {
        base.MouseWheel(args);

        if (args.Delta.Y == 0)
            return;

        Turn(_value + Math.Sign(args.Delta.Y) * Click);
        args.Handle();
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        _shown = !_drawn || _config.GetCVar(CCVars.ReducedMotion)
            ? _value
            : MathHelper.Lerp(_shown, _value, Math.Min(1, args.DeltaSeconds * 18));
        _drawn = true;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var center = new Vector2(MathF.Round(Center.X / DevicePen.Cell), Center.Y / DevicePen.Cell);
        for (var value = MinValue; value <= MaxValue; value += Click)
        {
            var printed = value == MinValue || value == MaxValue || value % Step == 0;
            var angle = Angle(value);
            var way = new Vector2(MathF.Sin(angle), -MathF.Cos(angle));
            pen.Line(center + way * 17, center + way * (printed ? 21 : 18.5f), 1, RedEnd && value == MaxValue ? DevicePalettes.Rust : DevicePalettes.TextDim);

            // Numbers too close to the last one would run into it.
            if (printed && (value == MaxValue || MaxValue - value >= Step / 2f))
                pen.Text(_font, value.ToString(), center.X + way.X * 27, center.Y + way.Y * 26, RedEnd && value == MaxValue ? DevicePalettes.Rust : DevicePalettes.ShellInk);
        }

        var light = _dragged ? 1.2f : 1f;
        var half = _knob.Width / DevicePen.Cell / 2;
        pen.Texture(_knob, center.X - MathF.Floor(half), center.Y - MathF.Floor(half), new Color(light, light, light));

        var pointer = Angle(_shown);
        var turned = new Vector2(MathF.Sin(pointer), -MathF.Cos(pointer));
        pen.Line(center + turned * 4, center + turned * 13, 2, DevicePalettes.Paper);
    }
}
