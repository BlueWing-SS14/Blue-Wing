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
using Robust.Shared.Timing;

namespace Content.Client._BW.Device;

/// <summary>
///     A needle instrument: an aged card with a printed scale. Shows roughly where a value is, the exact number goes on
///     a <see cref="DeviceDrum"/> next to it, never on a digital readout. The needle swings to a new value, and past the end of the scale it rests on the stop.
/// </summary>
public sealed partial class DeviceDial : Control
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    /// <summary>Half of the angle the needle covers, from straight up.</summary>
    private const float Sweep = 0.92f;

    /// <summary>The needle and the scale are drawn in squares of this many virtual pixels, like the textures.</summary>
    private const float Cell = 2;

    private const int Ticks = 20;

    private const float Stiffness = 90;
    private const float Damping = 13;

    private readonly StyleBoxTexture _card;
    private readonly Label _unit;
    private readonly Font _font;

    private float _position;
    private float _speed;

    public float Value { get; set; }
    public float MinValue { get; set; }
    public float MaxValue { get; set; } = 1;

    /// <summary>From this value up the scale is red. Off by default.</summary>
    public float DangerFrom { get; set; } = float.PositiveInfinity;

    /// <summary>Up to this value the scale is red. Off by default.</summary>
    public float DangerTo { get; set; } = float.NegativeInfinity;

    /// <summary>A brass pointer on the rim of the scale, for a threshold or a rating. None by default.</summary>
    public float? Mark { get; set; }

    /// <summary>Whether the big marks have numbers under them. Needs a bigger dial than the usual one.</summary>
    public bool Numbers { get; set; }

    /// <summary>The line of the scale gets thicker towards its end, as on flow meters.</summary>
    public bool Wedge { get; set; }

    /// <summary>What is printed inside the scale at the start of its red end.</summary>
    public string? DangerText { get; set; }

    /// <summary>What is printed on the card, usually the unit.</summary>
    public string? Unit
    {
        get => _unit.Text;
        set => _unit.Text = value;
    }

    public DeviceDial()
    {
        IoCManager.InjectDependencies(this);

        _card = new StyleBoxTexture { Texture = _cache.GetTexture(DeviceStylesheet.DeviceRoot / "dial.png") };
        _card.SetPatchMargin(StyleBox.Margin.All, 6);
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);

        SetSize = new Vector2(148, 84);
        AddChild(_unit = new Label
        {
            StyleClasses = { DeviceClass.InkDim },
            HorizontalAlignment = HAlignment.Right,
            VerticalAlignment = VAlignment.Bottom,
            // In the corner, the needle never gets there.
            Margin = new Thickness(0, 0, 10, 6),
        });
    }

    /// <summary>
    ///     Puts the needle at the value at once.
    /// </summary>
    public void Settle()
    {
        _position = Fraction(Value);
        _speed = 0;
    }

    private float Fraction(float value)
    {
        var range = MaxValue - MinValue;
        if (range <= 0 || !float.IsFinite(value))
            return 0;

        return Math.Clamp((value - MinValue) / range, 0, 1);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var target = Fraction(Value);
        if (_config.GetCVar(CCVars.ReducedMotion))
        {
            _position = target;
            _speed = 0;
            return;
        }

        // A spring with a little overshoot. Long frames would make it explode, so they are cut.
        var time = Math.Min(args.DeltaSeconds, 0.04f);
        _speed += ((target - _position) * Stiffness - _speed * Damping) * time;
        _position = Math.Clamp(_position + _speed * time, -0.02f, 1.02f);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        _card.Draw(handle, PixelSizeBox, UIScale);

        var cell = Math.Max(1, MathF.Round(Cell * UIScale));
        var size = new Vector2(PixelWidth, PixelHeight) / cell;
        var pivot = new Vector2(MathF.Floor(size.X / 2), size.Y - 5);
        // The scale has to fit both ways.
        var radius = MathF.Min(size.Y - 11, (size.X / 2 - 6) / MathF.Sin(Sweep));

        for (var i = 0; i <= Ticks * 3; i++)
        {
            var at = i / (Ticks * 3f);
            var value = MinValue + at * (MaxValue - MinValue);
            var danger = value >= DangerFrom || value <= DangerTo;
            var color = danger ? DevicePalettes.DialDanger : DevicePalettes.DialInk;
            Plot(handle, cell, pivot, at, radius, radius + (danger ? 2 : 0) + (Wedge ? MathF.Floor(at * 5) : 0), color);

            if (i % 3 != 0)
                continue;

            var major = i / 3 % 5 == 0;
            Plot(handle, cell, pivot, at, radius - (major ? 5 : 2), radius, color);

            if (major && Numbers)
                Print(handle, cell, pivot, at, radius - 13, MathF.Round(value).ToString(), color);
        }

        if (DangerText is { } text && float.IsFinite(DangerFrom))
        {
            Print(handle, cell, pivot, Fraction(DangerFrom), radius - 13, text, DevicePalettes.DialDanger);
        }

        if (Mark is { } mark)
        {
            // Rests at the end of the scale and shows its red side when it is set beyond it.
            var at = Fraction(mark);
            var beyond = mark > MaxValue || mark < MinValue;
            Plot(handle, cell, pivot, at, radius + 1, radius + 4, DevicePalettes.Outline);
            Plot(handle, cell, pivot, at - 0.012f, radius - 2, radius + 4, beyond ? DevicePalettes.HandleRed : DevicePalettes.CopperDark);
            Plot(handle, cell, pivot, at + 0.012f, radius - 2, radius + 4, beyond ? DevicePalettes.HandleRedLight : DevicePalettes.Copper);
        }

        Plot(handle, cell, pivot, _position, 0, radius - 1, DevicePalettes.DialDanger);

        // The cap over the axle.
        handle.DrawRect(Box(pivot.X - 3, pivot.Y - 1, 7, 3, cell), DevicePalettes.DialInk);
        handle.DrawRect(Box(pivot.X - 2, pivot.Y - 2, 5, 1, cell), DevicePalettes.DialInk);
    }

    private void Print(DrawingHandleScreen handle, float cell, Vector2 pivot, float at, float distance, string text, Color color)
    {
        var angle = MathHelper.Lerp(-Sweep, Sweep, at);
        var middle = (pivot + new Vector2(MathF.Sin(angle), -MathF.Cos(angle)) * distance) * cell;
        var bounds = handle.GetDimensions(_font, text, UIScale);
        handle.DrawString(_font, new Vector2(MathF.Round(middle.X - bounds.X / 2), MathF.Round(middle.Y - bounds.Y / 2)), text, UIScale, color);
    }

    /// <summary>
    ///     A line along the needle at some place of the scale, between two distances from the axle.
    /// </summary>
    private static void Plot(DrawingHandleScreen handle, float cell, Vector2 pivot, float at, float from, float to, Color color)
    {
        var angle = MathHelper.Lerp(-Sweep, Sweep, at);
        var direction = new Vector2(MathF.Sin(angle), -MathF.Cos(angle));
        var last = new Vector2(float.NaN, float.NaN);
        for (var r = from; r <= to; r += 0.5f)
        {
            var point = pivot + direction * r;
            point = new Vector2(MathF.Round(point.X), MathF.Round(point.Y));
            if (point == last)
                continue;

            last = point;
            handle.DrawRect(Box(point.X, point.Y, 1, 1, cell), color);
        }
    }

    private static UIBox2 Box(float x, float y, float width, float height, float cell)
    {
        return UIBox2.FromDimensions(x * cell, y * cell, width * cell, height * cell);
    }
}
