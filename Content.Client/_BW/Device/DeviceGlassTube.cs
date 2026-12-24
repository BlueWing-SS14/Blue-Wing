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
///     A gauge glass on the side of a tank: a tube with the liquid in it, a red float and marks of the quarters.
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

    public Color Liquid = DevicePalettes.Fuel;
    public Color Surface = DevicePalettes.FuelLight;

    public DeviceGlassTube()
    {
        IoCManager.InjectDependencies(this);
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        MinSize = new Vector2(84, 120);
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
        const float top = 8;
        var bottom = height - 8;
        var length = bottom - top;

        pen.Rect(4, top, 12, length, DevicePalettes.Outline);
        pen.Rect(5, top, 10, length, DevicePalettes.Well);

        var surface = MathF.Round(bottom - _shown * length);
        if (_shown > 0)
        {
            pen.Rect(5, surface, 10, bottom - surface, Liquid);
            pen.Rect(5, surface, 10, 1, Surface);
        }

        // The float lies on the bottom of an empty tube.
        pen.Part(6, Math.Clamp(surface - 2, top, bottom - 4), 8, 4, DevicePalettes.HandleRed, DevicePalettes.HandleRedLight);
        // Light along the glass.
        pen.Rect(6, top, 1, length, DevicePalettes.Paper.WithAlpha(0.16f));

        pen.Part(2, top - 6, 16, 7, DevicePalettes.Copper, DevicePalettes.CopperLight);
        pen.Part(2, bottom - 1, 16, 7, DevicePalettes.Copper, DevicePalettes.CopperLight);

        for (var i = 0; i <= 8; i++)
        {
            var y = MathF.Round(bottom - length * i / 8);
            pen.Rect(18, y, i % 4 == 0 ? 6 : i % 2 == 0 ? 4 : 2, 1, DevicePalettes.TextDim);
            if (i % 4 == 0)
                pen.Text(_font, MathF.Round(Capacity * i / 8).ToString(), 33, y, DevicePalettes.ShellInk);
        }
    }
}
