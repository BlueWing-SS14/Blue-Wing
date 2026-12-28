// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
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
///     A mechanical counter: numbered drums behind a window, like on a water meter. Tells the exact number next to a
///     <see cref="DeviceDial"/>, where a digital readout would be out of place. An editable one has keys above and below
///     every drum, and a click on the window lets the number be typed in.
/// </summary>
public sealed partial class DeviceDrum : Control
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private const float DrumWidth = 20;
    private const float DrumHeight = 32;
    private const float KeyHeight = 14;
    private const float Border = 4;
    private const float PointWidth = 6;

    /// <summary>The marks on the keys are drawn in squares of this many virtual pixels, like the textures.</summary>
    private const float Cell = 2;

    private readonly StyleBoxTexture _well;
    private readonly StyleBoxTexture _key;
    private readonly StyleBoxTexture _keyPressed;
    private readonly DrumWindow _window;
    private readonly LineEdit _input;

    private float _value;
    /// <summary>What has been typed so far, shown as it is until the typing ends.</summary>
    private float? _typed;
    private bool _editable;
    private (int Drum, int Step)? _hovered;
    private bool _held;

    /// <summary>Drums before the point.</summary>
    public int Digits { get; set; } = 4;

    /// <summary>Red drums after the point.</summary>
    public int Decimals { get; set; }

    /// <summary>Adds a drum with a minus in front.</summary>
    public bool Signed { get; set; }

    public float MinValue { get; set; }
    public float MaxValue { get; set; } = float.PositiveInfinity;

    /// <summary>
    ///     The number on the drums. Setting it does not raise events and does not disturb someone who is typing.
    /// </summary>
    public float Value
    {
        get => _typed is { } typed ? Limit(typed) : _value;
        set
        {
            if (_typed == null)
                _value = float.IsFinite(value) ? value : 0;
        }
    }

    public bool Editable
    {
        get => _editable;
        set
        {
            _editable = value;
            MouseFilter = value ? MouseFilterMode.Stop : MouseFilterMode.Ignore;
            ToolTip = value ? Loc.GetString("bw-device-drum-hint") : null;
            InvalidateMeasure();
        }
    }

    /// <summary>The user is changing the number, called for every key.</summary>
    public event Action<float>? OnValueChanged;

    /// <summary>The user has turned a drum or has finished typing.</summary>
    public event Action<float>? OnCommitted;

    public DeviceDrum()
    {
        IoCManager.InjectDependencies(this);

        _well = Box("well.png", 4);
        _key = Box("key_small.png", 6);
        _keyPressed = Box("key_small_pressed.png", 6);

        HorizontalAlignment = HAlignment.Center;
        VerticalAlignment = VAlignment.Center;

        AddChild(_window = new DrumWindow(this, _cache));

        // Never seen. It is here because the engine already knows how to type into it.
        AddChild(_input = new LineEdit
        {
            Modulate = Color.Transparent,
            MouseFilter = MouseFilterMode.Ignore,
            RectClipContent = true,
        });
        _input.OnTextChanged += args => Type(args.Text);
        _input.OnTextEntered += _ => _input.ReleaseKeyboardFocus();
        _input.OnFocusExit += _ => FinishTyping();
    }

    private StyleBoxTexture Box(string name, float margin)
    {
        var box = new StyleBoxTexture { Texture = _cache.GetTexture(DeviceStylesheet.DeviceRoot / name) };
        box.SetPatchMargin(StyleBox.Margin.All, margin);
        return box;
    }

    private int Drums => Digits + Decimals;
    private float SignWidth => Signed ? DrumWidth : 0;
    private float WindowTop => _editable ? KeyHeight : 0;
    private long Scale => Power(Decimals);

    private static long Power(int exponent)
    {
        var result = 1L;
        for (var i = 0; i < exponent; i++)
        {
            result *= 10;
        }

        return result;
    }

    /// <summary>Left side of a drum, counted from the left side of the glass.</summary>
    private float DrumLeft(int drum)
    {
        return SignWidth + drum * DrumWidth + (Decimals > 0 && drum >= Digits ? PointWidth : 0);
    }

    private long ToUnits(float value)
    {
        var limit = Power(Drums) - 1;
        return (long) Math.Clamp(Math.Round((double) value * Scale), -limit, limit);
    }

    /// <summary>
    ///     The closest number that the drums can show and that is allowed.
    /// </summary>
    public float Limit(float value)
    {
        return Math.Clamp(ToUnits(value) / (float) Scale, MinValue, Math.Max(MinValue, MaxValue));
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        var size = GlassSize + new Vector2(Border * 2, Border * 2 + WindowTop * 2);
        _window.Measure(GlassSize);
        _input.Measure(Vector2.One);
        return size;
    }

    private Vector2 GlassSize => new(DrumLeft(Drums), DrumHeight);

    protected override Vector2 ArrangeOverride(Vector2 finalSize)
    {
        _window.Arrange(UIBox2.FromDimensions(new Vector2(Border, WindowTop + Border), GlassSize));
        _input.Arrange(UIBox2.FromDimensions(new Vector2(Border, WindowTop + Border), Vector2.One));
        return finalSize;
    }

    /// <summary>
    ///     The drum under the mouse and where a click there turns it: up, down, or nowhere on the glass.
    /// </summary>
    private (int Drum, int Step)? Find(Vector2 position)
    {
        for (var i = 0; i < Drums; i++)
        {
            var left = Border + DrumLeft(i);
            if (position.X < left || position.X >= left + DrumWidth)
                continue;

            return (i, position.Y < WindowTop ? 1 : position.Y >= Height - WindowTop ? -1 : 0);
        }

        return null;
    }

    private void Turn(int drum, int step)
    {
        var before = Value;
        var after = Limit((ToUnits(before) + step * Power(Drums - 1 - drum)) / (float) Scale);
        if (MathHelper.CloseTo(before, after))
            return;

        _value = after;
        UserInterfaceManager.ClickSound();
        OnValueChanged?.Invoke(after);
        OnCommitted?.Invoke(after);
    }

    private void Type(string text)
    {
        if (!_input.HasKeyboardFocus())
            return;

        if (text.Length == 0)
            _typed = 0;
        else if (float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var typed) && float.IsFinite(typed))
            _typed = typed;
        else
            return;

        OnValueChanged?.Invoke(Value);
    }

    private void FinishTyping()
    {
        if (_typed is not { } typed)
            return;

        _typed = null;
        _value = Limit(typed);
        // Not when the window has been closed halfway.
        if (IsInsideTree)
            OnCommitted?.Invoke(_value);
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (!_editable || args.Function != EngineKeyFunctions.UIClick)
            return;

        args.Handle();
        _hovered = Find(args.RelativePosition);
        if (_hovered is { Step: not 0 } hovered)
        {
            _held = true;
            Turn(hovered.Drum, hovered.Step);
            return;
        }

        _input.Clear();
        _input.GrabKeyboardFocus();
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);

        if (args.Function == EngineKeyFunctions.UIClick)
            _held = false;
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);
        _hovered = _editable ? Find(args.RelativePosition) : null;
    }

    protected override void MouseExited()
    {
        base.MouseExited();
        _hovered = null;
    }

    protected override void MouseWheel(GUIMouseWheelEventArgs args)
    {
        base.MouseWheel(args);

        if (!_editable || args.Delta.Y == 0 || Find(args.RelativePosition) is not { } found)
            return;

        // The number being typed is taken as it is.
        _input.ReleaseKeyboardFocus();
        Turn(found.Drum, Math.Sign(args.Delta.Y));
        args.Handle();
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var scale = UIScale;
        // A window taller than the screen can leave less room than the keys take.
        var glass = PixelHeight - WindowTop * 2 * scale;
        if (glass > 0)
            _well.Draw(handle, UIBox2.FromDimensions(0, WindowTop * scale, PixelWidth, glass), scale);

        if (!_editable)
            return;

        for (var i = 0; i < Drums; i++)
        {
            DrawKey(handle, i, 1);
            DrawKey(handle, i, -1);
        }
    }

    private void DrawKey(DrawingHandleScreen handle, int drum, int step)
    {
        var scale = UIScale;
        var hovered = _hovered == (drum, step);
        var held = hovered && _held;
        var top = step > 0 ? 0 : Height - KeyHeight;
        var left = Border + DrumLeft(drum);

        var key = held ? _keyPressed : _key;
        var palette = DevicePalettes.Key;
        key.Modulate = DeviceSheetlet.KeyTint(held ? palette.PressedElement : hovered ? palette.HoveredElement : palette.Element);
        key.Draw(handle, UIBox2.FromDimensions(left * scale, top * scale, DrumWidth * scale, KeyHeight * scale), scale);

        // An arrow of three rows.
        var color = hovered ? DevicePalettes.Accent : DevicePalettes.Text;
        for (var row = 0; row < 3; row++)
        {
            var width = (1 + row * 2) * Cell;
            var y = top + 4 + (step > 0 ? row : 2 - row) * Cell;
            handle.DrawRect(UIBox2.FromDimensions((left + (DrumWidth - width) / 2) * scale, y * scale, width * scale, Cell * scale), color);
        }
    }

    /// <summary>
    ///     The glass. A control of its own, so that the numbers half turned away are cut by its edges.
    /// </summary>
    private sealed class DrumWindow : Control
    {
        /// <summary>The digits of this font sit in the upper part of the line.</summary>
        private const float LineOffset = 4;

        private readonly DeviceDrum _drum;
        private readonly Font _font;
        private readonly Texture _shade;
        private float[] _shown = [];

        public DrumWindow(DeviceDrum drum, IResourceCache cache)
        {
            _drum = drum;
            _font = cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 24);
            _shade = cache.GetTexture(DeviceStylesheet.DeviceRoot / "drum.png");
            RectClipContent = true;
            MouseFilter = MouseFilterMode.Ignore;
        }

        private int Digit(int drum)
        {
            var units = Math.Abs(_drum.ToUnits(_drum._typed ?? _drum._value));
            return (int) (units / Power(_drum.Drums - 1 - drum) % 10);
        }

        protected override void FrameUpdate(FrameEventArgs args)
        {
            base.FrameUpdate(args);

            var settle = _drum._config.GetCVar(CCVars.ReducedMotion);
            if (_shown.Length != _drum.Drums)
            {
                _shown = new float[_drum.Drums];
                settle = true;
            }

            for (var i = 0; i < _shown.Length; i++)
            {
                var target = Digit(i);
                if (settle)
                {
                    _shown[i] = target;
                    continue;
                }

                // The short way round, through the nine and the zero if need be.
                var way = (target - _shown[i] + 15) % 10 - 5;
                _shown[i] = MathF.Abs(way) < 0.02f
                    ? target
                    : (_shown[i] + way * Math.Min(1, args.DeltaSeconds * 14) + 10) % 10;
            }
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);

            handle.DrawRect(PixelSizeBox, DevicePalettes.Well);

            if (_drum.Signed)
                DrawDrum(handle, 0, DevicePalettes.Header, _drum.ToUnits(_drum._typed ?? _drum._value) < 0 ? "-" : string.Empty, null, 0);

            for (var i = 0; i < _shown.Length; i++)
            {
                var digit = (int) MathF.Floor(_shown[i]);
                DrawDrum(handle,
                    _drum.DrumLeft(i),
                    i < _drum.Digits ? DevicePalettes.Header : DevicePalettes.DialDanger,
                    (digit % 10).ToString(),
                    ((digit + 1) % 10).ToString(),
                    _shown[i] - digit);
            }

            var scale = UIScale;
            if (_drum.Decimals > 0)
                handle.DrawRect(UIBox2.FromDimensions((_drum.DrumLeft(_drum.Digits) - 4) * scale, (DrumHeight - 8) * scale, 2 * scale, 4 * scale), DevicePalettes.Text);

            if (_drum._input.HasKeyboardFocus())
                handle.DrawRect(UIBox2.FromDimensions(0, PixelHeight - 2 * scale, PixelWidth, 2 * scale), DevicePalettes.Accent);
        }

        private void DrawDrum(DrawingHandleScreen handle, float left, Color face, string text, string? next, float turned)
        {
            var scale = UIScale;
            var box = UIBox2.FromDimensions(left * scale, 0, DrumWidth * scale, DrumHeight * scale);
            handle.DrawRect(box, face);
            DrawNumber(handle, box, text, -turned);
            if (next != null && turned > 0)
                DrawNumber(handle, box, next, 1 - turned);

            handle.DrawTextureRect(_shade, box);
        }

        private void DrawNumber(DrawingHandleScreen handle, UIBox2 box, string text, float offset)
        {
            var scale = UIScale;
            var size = handle.GetDimensions(_font, text, scale);
            var at = new Vector2(
                box.Left + (box.Width - size.X) / 2,
                box.Top + (box.Height - _font.GetLineHeight(scale)) / 2 + LineOffset * scale + offset * box.Height);
            handle.DrawString(_font, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), text, scale, DevicePalettes.Text);
        }
    }
}
