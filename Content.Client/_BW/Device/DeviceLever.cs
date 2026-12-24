// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.Input;
using Robust.Shared.Timing;

namespace Content.Client._BW.Device;

/// <summary>
///     A lever that stops at numbered positions, zero at the bottom. Click a number or drag the grip. The lever only asks
///     for a position, the machine moves it by setting <see cref="Step"/>.
/// </summary>
public sealed partial class DeviceLever : Control
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private const float TrackLeft = 34;
    private const float TrackWidth = 48;
    private const float Inset = 26;

    private readonly StyleBoxTexture _track;
    private readonly Texture _knob;
    private readonly Font _font;

    private float _shown;
    private int? _dragged;
    private int _position;

    /// <summary>The highest number on the plate.</summary>
    public int Positions { get; set; } = 4;

    /// <summary>The highest position that can be chosen now.</summary>
    public int Limit { get; set; } = 4;

    /// <summary>From this position up the marks are red.</summary>
    public int DangerFrom { get; set; } = int.MaxValue;

    /// <summary>
    ///     The position a sealed pin keeps the grip out of, if there is a pin. When the limit lets the grip there
    ///     anyway, the pin has been sheared and only its stumps are left.
    /// </summary>
    public int? Pin { get; set; }

    public int Step
    {
        get => _position;
        set => _position = Math.Clamp(value, 0, Positions);
    }

    private bool _disabled;

    public bool Disabled
    {
        get => _disabled;
        set
        {
            _disabled = value;
            if (value)
                _dragged = null;
        }
    }

    public event Action<int>? OnPositionSelected;

    public DeviceLever()
    {
        IoCManager.InjectDependencies(this);

        _track = new StyleBoxTexture { Texture = _cache.GetTexture(DeviceStylesheet.DeviceRoot / "lever_track.png") };
        _track.SetPatchMargin(StyleBox.Margin.Vertical, 16);
        _knob = _cache.GetTexture(DeviceStylesheet.DeviceRoot / "lever_knob.png");
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);

        MouseFilter = MouseFilterMode.Stop;
        SetWidth = 96;
        MinHeight = 190;
    }

    /// <summary>Middle of a position, in virtual pixels from the top.</summary>
    private float PositionY(float position)
    {
        return Height - Inset - position / Math.Max(1, Positions) * (Height - 2 * Inset);
    }

    private int PositionAt(float y)
    {
        var at = (Height - Inset - y) / Math.Max(1, Height - 2 * Inset) * Positions;
        return Math.Clamp((int) MathF.Round(at), 0, Math.Min(Limit, Positions));
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (Disabled || args.Function != EngineKeyFunctions.UIClick)
            return;

        _dragged = PositionAt(args.RelativePosition.Y);
        args.Handle();
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);

        if (_dragged != null)
            _dragged = PositionAt(args.RelativePosition.Y);
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);

        if (args.Function != EngineKeyFunctions.UIClick || _dragged is not { } chosen)
            return;

        _dragged = null;
        args.Handle();
        if (chosen == Step)
            return;

        UserInterfaceManager.GetUIController<DeviceSoundUIController>().Play(DeviceSound.Breaker);
        OnPositionSelected?.Invoke(chosen);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var target = _dragged ?? Step;
        _shown = _config.GetCVar(CCVars.ReducedMotion)
            ? target
            : MathHelper.Lerp(_shown, target, Math.Min(1, args.DeltaSeconds * 16));
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var scale = UIScale;
        _track.Draw(handle, UIBox2.FromDimensions(TrackLeft * scale, 0, TrackWidth * scale, PixelHeight), scale);

        for (var i = 0; i <= Positions; i++)
        {
            var y = PositionY(i) * scale;
            var color = i > Limit || Disabled
                ? DevicePalettes.TextFaint
                : i >= DangerFrom
                    ? DevicePalettes.Rust
                    : i == Step ? DevicePalettes.Accent : DevicePalettes.TextDim;

            var text = i.ToString();
            var size = handle.GetDimensions(_font, text, scale);
            handle.DrawString(_font, new Vector2(4 * scale, MathF.Round(y - size.Y / 2)), text, scale, color);
            handle.DrawRect(UIBox2.FromDimensions(18 * scale, MathF.Round(y - scale), 12 * scale, 2 * scale), color);
        }

        if (Pin is { } pin)
            DrawPin(handle, MathF.Round(PositionY(pin - 0.5f)), Limit >= pin);

        var light = Disabled ? 0.5f : _dragged != null ? 1.15f : 1f;
        var knob = new Vector2(_knob.Width, _knob.Height);
        var at = new Vector2(TrackLeft + (TrackWidth - knob.X) / 2, MathF.Round(PositionY(_shown) - knob.Y / 2));
        handle.DrawTextureRect(_knob, UIBox2.FromDimensions(at * scale, knob * scale), new Color(light, light, light));
    }

    private void DrawPin(DrawingHandleScreen handle, float y, bool sheared)
    {
        var pen = new DevicePen(handle, UIScale);
        var row = MathF.Round(y / DevicePen.Cell);
        var left = TrackLeft / DevicePen.Cell - 1;
        var right = left + TrackWidth / DevicePen.Cell + 2;
        if (sheared)
        {
            pen.Part(left, row - 2, 7, 5, DevicePalettes.SteelDark, DevicePalettes.Steel);
            pen.Rect(left + 6, row - 1, 2, 2, DevicePalettes.Steel);
            pen.Part(right - 6, row - 2, 6, 5, DevicePalettes.SteelDark, DevicePalettes.Steel);
            pen.Rect(right - 7, row, 1, 2, DevicePalettes.Steel);
            return;
        }

        pen.Part(left, row - 2, right - left, 5, DevicePalettes.SteelDark, DevicePalettes.Steel);
        // The seal hangs on a wire at the end.
        pen.Rect(right - 2, row + 3, 1, 4, DevicePalettes.Steel);
        pen.Part(right - 5, row + 7, 7, 7, DevicePalettes.HandleRed, DevicePalettes.HandleRedLight);
    }
}
