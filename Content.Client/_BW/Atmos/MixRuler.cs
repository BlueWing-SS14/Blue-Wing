// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Input;

namespace Content.Client._BW.Atmos;

/// <summary>
///     Two strips that share one groove: the more one of them is pulled out, the less is left of the other. A red pointer
///     below stands where the mixture really is, until the new one is set. The ends have the notches of their pipes.
/// </summary>
public sealed class MixRuler : Control
{
    private const float Side = 4;
    private readonly Font _font;
    private bool _held;

    /// <summary>The share of the first pipe, in percent.</summary>
    public float Share;

    /// <summary>The share the machine works with now.</summary>
    public float Applied;

    /// <summary>The border has been moved to this share.</summary>
    public event Action<float>? OnMoved;

    public MixRuler()
    {
        MouseFilter = MouseFilterMode.Stop;
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
    }

    private void Move(float x)
    {
        var cell = DevicePen.WholeCell(UIScale) / UIScale;
        var share = MathF.Round(Math.Clamp((x / cell - Side) / (Width / cell - Side * 2), 0, 1) * 100);
        if (MathHelper.CloseTo(share, Share))
            return;

        Share = share;
        OnMoved?.Invoke(share);
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (args.Function != EngineKeyFunctions.UIClick)
            return;

        _held = true;
        Move(args.RelativePosition.X);
        args.Handle();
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

        if (_held)
            Move(args.RelativePosition.X);
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return new Vector2(220, DevicePen.Fit(0, 31, UIScale).Y);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = DevicePen.Whole(handle, UIScale);
        var width = pen.Cells(Width);
        var length = width - Side * 2;
        var border = Side + MathF.Round(Math.Clamp(Share, 0, 100) / 100 * length);

        pen.Rect(Side - 1, 3, length + 2, 9, DevicePalettes.Outline);
        pen.Rect(Side, 4, border - Side, 7, DevicePalettes.Copper);
        pen.Rect(Side, 4, border - Side, 1, DevicePalettes.CopperLight);
        pen.Rect(border, 4, Side + length - border, 7, DevicePalettes.Steel);
        pen.Rect(border, 4, Side + length - border, 1, DevicePalettes.Paper);

        for (var i = 0; i <= 20; i++)
        {
            pen.Rect(MathF.Round(Side + length * i / 20), 13, 1, i % 10 == 0 ? 5 : i % 2 == 0 ? 3 : 2, DevicePalettes.TextDim);
        }

        var applied = MathF.Round(Side + Math.Clamp(Applied, 0, 100) / 100 * length);
        for (var i = 0; i < 4; i++)
        {
            pen.Rect(applied - i, 15 + i, 1 + i * 2, 1, DevicePalettes.HandleRedLight);
        }

        // Which end belongs to which pipe, and the even mixture in the middle.
        PipeNotch.Draw(pen, 0, 21, 1);
        PipeNotch.Draw(pen, width - 10, 21, 2);
        pen.Text(_font, "50/50", MathF.Round(Side + length / 2), 26, DevicePalettes.ShellInk);

        pen.Part(border - 3, 0, 7, 14, _held ? DevicePalettes.Steel : DevicePalettes.SteelDark, DevicePalettes.Paper);
        pen.Rect(border, 2, 1, 10, DevicePalettes.Paper);
    }
}
