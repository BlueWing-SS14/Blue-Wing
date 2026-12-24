// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Client._BW.Jukebox;

/// <summary>
///     The record behind the glass of a jukebox. Its label turns while the music plays, and the arm shows how much of the
///     song has gone by. A click starts and pauses it.
/// </summary>
public sealed partial class JukeboxTurntable : BaseButton
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private const int Frames = 8;
    /// <summary>Thirty-three turns a minute.</summary>
    private const float FrameTime = 60f / 33 / Frames;
    private const float Cell = 2;

    // Geometry in virtual pixels, the record is centred on Center.
    private static readonly Vector2 Center = new(100, 100);
    private static readonly Vector2 Pivot = new(210, 28);
    private const float ArmLength = 118;
    private const float OuterGroove = 84;
    private const float InnerGroove = 40;
    private const float RestAngle = 1.02f;

    private readonly Texture _record;
    private readonly Texture _label;

    private float _time;
    private int _frame;
    private float _arm = RestAngle;

    private readonly Font _font;

    public bool Playing { get; set; }

    /// <summary>The code of the card, typed on the label of its record.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Whether a record lies on the plate.</summary>
    public bool Loaded { get; set; }

    /// <summary>Played part of the song, from 0 to 1. Null puts the arm back on its rest.</summary>
    public float? Progress { get; set; }

    public Color LabelColor { get; set; } = DevicePalettes.Rust;

    public JukeboxTurntable()
    {
        IoCManager.InjectDependencies(this);

        _record = _cache.GetTexture(DeviceStylesheet.DeviceRoot / "record.png");
        _label = _cache.GetTexture(DeviceStylesheet.DeviceRoot / "record_label.png");
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        MouseFilter = MouseFilterMode.Stop;
        SetSize = new Vector2(236, 200);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var still = _config.GetCVar(CCVars.ReducedMotion);
        if (Playing && !still)
        {
            _time += args.DeltaSeconds;
            if (_time >= FrameTime)
            {
                _frame = (_frame + (int) (_time / FrameTime)) % Frames;
                _time %= FrameTime;
            }
        }

        var target = RestAngle;
        if (Progress is { } progress)
        {
            // The arm turns by the angle that puts the needle on the groove.
            var groove = MathHelper.Lerp(OuterGroove, InnerGroove, Math.Clamp(progress, 0, 1));
            var reach = (Center - Pivot).Length();
            target = MathF.Acos((reach * reach + ArmLength * ArmLength - groove * groove) / (2 * reach * ArmLength));
        }

        _arm = still ? target : MathHelper.Lerp(_arm, target, Math.Min(1, args.DeltaSeconds * 5));
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        // The plate under the record.
        handle.DrawCircle(Center * UIScale, 98 * UIScale, DevicePalettes.Well);
        handle.DrawCircle(Center * UIScale, 95 * UIScale, DevicePalettes.Plate);
        handle.DrawCircle(Center * UIScale, 5 * UIScale, DevicePalettes.TextFaint);

        if (Loaded)
        {
            var light = IsHovered ? 1.2f : 1f;
            DrawCentered(handle, _record, UIBox2.FromDimensions(Vector2.Zero, _record.Size), new Color(light, light, light));

            var size = _label.Height;
            DrawCentered(handle, _label, UIBox2.FromDimensions(_frame * size, 0, size, size), LabelColor);
            DrawCode(handle);
        }
        else
        {
            // Nothing but the washer on the spindle.
            handle.DrawCircle(Center * UIScale, 16 * UIScale, DevicePalettes.Outline);
            handle.DrawCircle(Center * UIScale, 14 * UIScale, DevicePalettes.TextDim);
            handle.DrawCircle(Center * UIScale, 11 * UIScale, DevicePalettes.TextFaint);
            handle.DrawCircle(Center * UIScale, 5 * UIScale, DevicePalettes.Outline);
            handle.DrawCircle(Center * UIScale, 3 * UIScale, DevicePalettes.Text);
        }

        DrawArm(handle);
    }

    /// <summary>
    ///     The code turns together with the paper it is typed on.
    /// </summary>
    private void DrawCode(DrawingHandleScreen handle)
    {
        var old = handle.GetTransform();
        var turn = Matrix3x2.CreateRotation(MathF.Tau * _frame / Frames, Center * UIScale);
        handle.SetTransform(turn * old);
        var size = handle.GetDimensions(_font, Code, UIScale);
        var at = Center * UIScale - new Vector2(size.X / 2, 9 * UIScale + size.Y);
        at = new Vector2(MathF.Round(at.X), MathF.Round(at.Y));
        if (Code.Length > 0)
        {
            // A slip of the same paper and ink as on the card.
            var slip = UIBox2.FromDimensions(at - new Vector2(4, 2) * UIScale, size + new Vector2(8, 4) * UIScale);
            handle.DrawRect(slip, DevicePalettes.Paper);
            handle.DrawString(_font, at, Code, UIScale, DevicePalettes.InkRed);
        }

        handle.SetTransform(old);
    }

    private void DrawCentered(DrawingHandleScreen handle, Texture texture, UIBox2 region, Color color)
    {
        var box = UIBox2.FromDimensions((Center - region.Size / 2) * UIScale, region.Size * UIScale);
        handle.DrawTextureRectRegion(texture, box, region, color);
    }

    private void DrawArm(DrawingHandleScreen handle)
    {
        var toCenter = Center - Pivot;
        var angle = MathF.Atan2(toCenter.Y, toCenter.X) - _arm;
        var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        var side = new Vector2(-direction.Y, direction.X);

        // The shadow first, then the tube and the head with the needle.
        Line(handle, Pivot + new Vector2(4, 6), direction, -18, ArmLength, 2, DevicePalettes.Well.WithAlpha(0.6f));
        Line(handle, Pivot, direction, -18, ArmLength, 2, DevicePalettes.TextDim);
        Line(handle, Pivot - side * 2, direction, -18, ArmLength - 14, 1, DevicePalettes.Text);
        Line(handle, Pivot, direction, -26, -12, 6, DevicePalettes.TextFaint);
        Line(handle, Pivot, direction, ArmLength - 14, ArmLength + 4, 5, DevicePalettes.Key.Element);
        Line(handle, Pivot, direction, ArmLength - 14, ArmLength + 4, 2, DevicePalettes.TextFaint);

        handle.DrawCircle(Pivot * UIScale, 14 * UIScale, DevicePalettes.Well);
        handle.DrawCircle(Pivot * UIScale, 12 * UIScale, DevicePalettes.Key.Element);
        handle.DrawCircle(Pivot * UIScale, 6 * UIScale, DevicePalettes.TextDim);
    }

    /// <summary>
    ///     A thick line in squares of the texture grid, so that the arm matches the record.
    /// </summary>
    private void Line(DrawingHandleScreen handle, Vector2 start, Vector2 direction, float from, float to, int width, Color color)
    {
        var last = new Vector2(float.NaN, float.NaN);
        for (var r = from; r <= to; r += Cell / 2)
        {
            var point = (start + direction * r) / Cell;
            point = new Vector2(MathF.Round(point.X), MathF.Round(point.Y));
            if (point == last)
                continue;

            last = point;
            var corner = (point - new Vector2(width / 2, width / 2)) * Cell;
            handle.DrawRect(UIBox2.FromDimensions(corner * UIScale, new Vector2(width * Cell, width * Cell) * UIScale), color);
        }
    }
}
