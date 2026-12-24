// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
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

namespace Content.Client._BW.Radio;

/// <summary>
///     Names printed round a drum behind a window. The one between the fixed marks is chosen. Turned with the wheel, with
///     the ribbed edge on the right, or by a click on a name.
/// </summary>
public sealed partial class ChannelDrum : BaseButton
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private const float Row = 12;
    private const int Around = 2;
    private const float Edge = 17;

    /// <summary>How far the edge of the drum stands out over and under the window.</summary>
    private const float Bulge = 4;

    /// <summary>How long the drum has to rest before it counts as set.</summary>
    private const float SettleTime = 0.25f;

    /// <summary>How long the hand has the last word over the machine.</summary>
    private const float HoldTime = 0.8f;

    private readonly Font _font;

    private int _selected = -1;
    private float _position = -1;
    private float _settle;
    private float _hold;

    public List<string> Names { get; } = new();

    public event Action<int>? OnChosen;

    /// <summary>
    ///     The name between the marks, -1 for none. Ignored for a moment after the player has turned the drum.
    /// </summary>
    public int Selected
    {
        get => _selected;
        set
        {
            if (_hold <= 0)
                _selected = value;
        }
    }

    public ChannelDrum()
    {
        IoCManager.InjectDependencies(this);
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        MouseFilter = MouseFilterMode.Stop;
        RectClipContent = true;
        SetHeight = ((2 * Around + 1) * Row + 4 + Bulge * 2) * DevicePen.Cell;
        MinWidth = 200;
    }

    /// <summary>
    ///     Puts the drum in place without rolling, for a window that has just been opened.
    /// </summary>
    public void Settle()
    {
        _position = _selected;
    }

    private void Turn(int to)
    {
        to = Math.Clamp(to, 0, Names.Count - 1);
        if (Disabled || Names.Count == 0 || to == _selected)
            return;

        _selected = to;
        _settle = SettleTime;
        _hold = HoldTime;
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (args.Function != EngineKeyFunctions.UIClick)
            return;

        var cell = args.RelativePosition / DevicePen.Cell;
        var middle = Height / DevicePen.Cell / 2;
        // The edge goes one name at a time, up or down from its middle.
        var by = cell.X > Width / DevicePen.Cell - Edge
            ? cell.Y < middle ? -1 : 1
            : (int) MathF.Round((cell.Y - middle) / Row);
        Turn(_selected + by);
        args.Handle();
    }

    protected override void MouseWheel(GUIMouseWheelEventArgs args)
    {
        base.MouseWheel(args);

        if (Disabled || args.Delta.Y == 0)
            return;

        Turn(_selected - Math.Sign(args.Delta.Y));
        args.Handle();
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        _hold = Math.Max(0, _hold - args.DeltaSeconds);
        if (_settle > 0 && (_settle -= args.DeltaSeconds) <= 0)
            OnChosen?.Invoke(_selected);

        _position = _config.GetCVar(CCVars.ReducedMotion) || MathF.Abs(_selected - _position) < 0.02f
            ? _selected
            : MathHelper.Lerp(_position, _selected, Math.Min(1, args.DeltaSeconds * 14));
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);
        var middle = height / 2;
        var glass = width - Edge + 1;
        pen.Rect(0, Bulge, glass, height - Bulge * 2, DevicePalettes.Outline);

        // The paper goes away into the dark above and below.
        var paper = glass - 4;
        for (var i = -Around; i <= Around; i++)
        {
            var light = 1f - 0.3f * Math.Abs(i);
            pen.Rect(2, middle + (i - 0.5f) * Row, paper, Row, Shade(DevicePalettes.Paper, light * 0.86f));
        }

        for (var i = 0; i < Names.Count; i++)
        {
            var away = i - _position;
            if (MathF.Abs(away) > Around + 0.6f)
                continue;

            var y = middle + away * Row;
            pen.Rect(2, y + Row / 2, paper, 1, DevicePalettes.TextFaint);
            pen.Text(_font, Names[i], 2 + paper / 2, y, MathF.Abs(away) < 0.5f ? DevicePalettes.Ink : DevicePalettes.InkDim);
        }

        // The marks are on the housing and never move.
        pen.Rect(2, middle - 1, 6, 2, DevicePalettes.HandleRed);
        pen.Rect(paper - 4, middle - 1, 6, 2, DevicePalettes.HandleRed);

        // The frame of the window hides the names that go out of it.
        pen.Rect(0, 0, glass, Bulge, DevicePalettes.Key.PressedElement);
        pen.Rect(0, height - Bulge, glass, Bulge, DevicePalettes.Key.PressedElement);
        pen.Rect(0, Bulge, glass, 2, DevicePalettes.Outline);
        pen.Rect(0, height - Bulge - 2, glass, 2, DevicePalettes.Outline);
        pen.Rect(0, height - Bulge, glass, 1, DevicePalettes.SteelDark);

        DrawEdge(pen, glass, height, middle);
    }

    /// <summary>
    ///     The toothed edge that stands out of the housing. Its ribs go together with the names, and the middle, where the
    ///     finger lies, is rubbed smooth.
    /// </summary>
    private void DrawEdge(DevicePen pen, float left, float height, float middle)
    {
        const float pitch = Row / 3;
        var face = Edge - 3;
        for (var y = 0f; y < height; y++)
        {
            // It is round, so its far ends are narrower.
            var away = MathF.Abs(y + 0.5f - middle) / middle;
            var inset = away > 0.94f ? 2 : away > 0.86f ? 1 : 0;
            pen.Rect(left, y, face + 2 - inset, 1, DevicePalettes.Outline);
            pen.Rect(left + 1, y, face - inset, 1, Shade(DevicePalettes.SteelDark, 1 - 0.75f * away * away));
        }

        var light = IsHovered && !Disabled ? DevicePalettes.Paper : DevicePalettes.Steel;
        var turn = (_position * Row % pitch + pitch) % pitch;
        for (var y = -turn; y < height; y += pitch)
        {
            var row = MathF.Round(y);
            if (row < 1 || row > height - 3)
                continue;

            var away = MathF.Abs(row - middle) / middle;
            var bright = 1 - 0.75f * away * away;
            pen.Rect(left + 1, row, face + 1, 1, Shade(light, bright));
            pen.Rect(left + 1, row + 1, face, 1, DevicePalettes.Outline);
            if (away > 0.2f)
                continue;

            // Worn by the thumb.
            pen.Rect(left + 4, row, face - 6, 1, Shade(DevicePalettes.Paper, 0.9f));
            pen.Rect(left + 4, row + 1, face - 6, 1, DevicePalettes.SteelDark);
        }
    }

    private static Color Shade(Color color, float light)
    {
        return new Color(color.R * light, color.G * light, color.B * light);
    }
}
