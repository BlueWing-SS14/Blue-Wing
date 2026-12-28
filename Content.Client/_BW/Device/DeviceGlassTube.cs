// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Client._BW.Device;

/// <summary>
///     A gauge glass on the side of a tank: a tube with the liquid in it, a red float and marks of the quarters. A pipe
///     goes from its lower end to the drain, which is whatever stands right under it.
/// </summary>
public sealed partial class DeviceGlassTube : Control
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private readonly Font _font;
    private float _shown;
    private bool _drawn;

    /// <summary>From 0 to 1.</summary>
    public float Level;

    /// <summary>What a full tube holds, printed at its top.</summary>
    public float Capacity;

    /// <summary>What the marks count, printed next to the top one.</summary>
    public string? Unit { get; set; }

    public Color Liquid = DevicePalettes.Fuel;
    public Color Surface = DevicePalettes.FuelLight;

    public DeviceGlassTube()
    {
        IoCManager.InjectDependencies(this);
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        MinSize = new Vector2(148, 140);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var target = float.IsFinite(Level) ? Math.Clamp(Level, 0, 1) : 0;
        _shown = !_drawn || _config.GetCVar(CCVars.ReducedMotion)
            ? target
            : MathHelper.Lerp(_shown, target, Math.Min(1, args.DeltaSeconds * 5));
        _drawn = true;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var height = MathF.Floor(Height / DevicePen.Cell);
        const float left = 28;
        const float top = 8;
        var bottom = height - 22;
        var length = bottom - top;

        // The side of the tank with its rivets, and the two pipes that come out of it.
        pen.Part(0, 0, 16, bottom + 8, DevicePalettes.Key.Element, DevicePalettes.Steel);
        pen.Rect(12, 1, 1, bottom + 6, DevicePalettes.Key.PressedElement);
        for (var y = 5f; y < bottom + 4; y += 14)
        {
            pen.Rect(4, y, 2, 2, DevicePalettes.Steel);
            pen.Rect(4, y + 1, 2, 1, DevicePalettes.Outline);
        }

        Pipe(pen, 15, top - 5, left - 14);
        Pipe(pen, 15, bottom, left - 14);

        pen.Rect(left + 4, top, 12, length, DevicePalettes.Outline);
        pen.Rect(left + 5, top, 10, length, DevicePalettes.Well);

        var surface = MathF.Round(bottom - _shown * length);
        if (_shown > 0)
        {
            pen.Rect(left + 5, surface, 10, bottom - surface, Liquid);
            pen.Rect(left + 5, surface, 10, 1, Surface);
        }

        // The float lies on the bottom of an empty tube.
        pen.Part(left + 6, Math.Clamp(surface - 2, top, bottom - 4), 8, 4, DevicePalettes.HandleRed, DevicePalettes.HandleRedLight);
        // Light along the glass.
        pen.Rect(left + 6, top, 1, length, DevicePalettes.Paper.WithAlpha(0.16f));

        pen.Part(left + 2, top - 6, 16, 7, DevicePalettes.Copper, DevicePalettes.CopperLight);
        // Down to the drain through a coupling.
        pen.Rect(left + 6, bottom + 5, 8, height - bottom + 2, DevicePalettes.Outline);
        pen.Rect(left + 7, bottom + 5, 6, height - bottom + 1, DevicePalettes.Copper);
        pen.Rect(left + 7, bottom + 5, 2, height - bottom + 1, DevicePalettes.CopperLight);
        pen.Part(left + 3, bottom + 10, 14, 6, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Rect(left + 7, bottom + 12, 1, 3, DevicePalettes.Outline);
        pen.Rect(left + 12, bottom + 12, 1, 3, DevicePalettes.Outline);
        pen.Part(left + 2, bottom - 1, 16, 7, DevicePalettes.Copper, DevicePalettes.CopperLight);

        for (var i = 0; i <= 8; i++)
        {
            var y = MathF.Round(bottom - length * i / 8);
            pen.Rect(left + 18, y, i % 4 == 0 ? 6 : i % 2 == 0 ? 4 : 2, 1, DevicePalettes.TextDim);
            if (i % 4 != 0)
                continue;

            pen.Text(_font, MathF.Round(Capacity * i / 8).ToString(), left + 33, y, DevicePalettes.ShellInk);
            if (i == 8 && Unit != null)
                pen.Text(_font, Unit, left + 33, y + 7, DevicePalettes.TextDim);
        }
    }

    private static void Pipe(DevicePen pen, float x, float y, float length)
    {
        pen.Rect(x, y - 1, length, 7, DevicePalettes.Outline);
        pen.Rect(x, y, length, 5, DevicePalettes.Copper);
        pen.Rect(x, y, length, 1, DevicePalettes.CopperLight);
        pen.Part(x, y - 3, 5, 11, DevicePalettes.SteelDark, DevicePalettes.Steel);
    }
}
