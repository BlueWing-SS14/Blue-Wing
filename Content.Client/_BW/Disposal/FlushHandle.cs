// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Client._BW.Disposal;

/// <summary>
///     The bar of a disposal chute that is pulled down on two rods. It stays down until the chute has flushed.
/// </summary>
public sealed partial class FlushHandle : BaseButton
{
    private const float Top = 8;
    private const float Way = 32;

    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private readonly Font _font;
    private float _shown;
    private bool _drawn;

    /// <summary>Stamped under the bar.</summary>
    public string Text { get; set; } = string.Empty;

    public FlushHandle()
    {
        IoCManager.InjectDependencies(this);
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        ToggleMode = true;
        MouseFilter = MouseFilterMode.Stop;
        SetSize = new Vector2(116, 148);
        HorizontalAlignment = HAlignment.Center;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var target = Pressed || DrawMode == DrawModeEnum.Pressed ? 1f : 0f;
        _shown = !_drawn || _config.GetCVar(CCVars.ReducedMotion) || MathF.Abs(target - _shown) < 0.02f
            ? target
            : MathHelper.Lerp(_shown, target, Math.Min(1, args.DeltaSeconds * 16));
        _drawn = true;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        pen.Rect(0, 0, 58, 74, DevicePalettes.Outline);
        pen.Rect(1, 1, 56, 72, DevicePalettes.Well);
        pen.Rect(0, 73, 58, 1, DevicePalettes.SteelDark);

        // Which way it goes.
        for (var i = 0; i < 3; i++)
        {
            for (var x = 0; x < 5; x++)
            {
                pen.Rect(24 + x, 26 + i * 8 + x, 2, 2, DevicePalettes.SteelDark);
                pen.Rect(32 - x, 26 + i * 8 + x, 2, 2, DevicePalettes.SteelDark);
            }
        }

        var bar = MathF.Round(Top + _shown * Way);
        Rod(12);
        Rod(41);

        var hovered = IsHovered && !Disabled;
        pen.Part(4, bar, 50, 13, hovered ? DevicePalettes.HandleRedLight : DevicePalettes.HandleRed, DevicePalettes.HandleRedLight);
        pen.Rect(5, bar + 10, 48, 2, DevicePalettes.DialDanger);
        for (var x = 14; x < 45; x += 3)
        {
            pen.Rect(x, bar + 3, 1, 6, DevicePalettes.Outline);
        }

        pen.Rect(1, 58, 56, 15, DevicePalettes.SteelDark);
        pen.Rect(1, 58, 56, 1, DevicePalettes.Steel);
        pen.Text(_font, Text, 29, 65, DevicePalettes.Paper);

        return;

        void Rod(float x)
        {
            pen.Rect(x, 1, 5, 57, DevicePalettes.Bakelite);
            pen.Rect(x + 1, 1, 3, bar, DevicePalettes.Steel);
            pen.Rect(x + 1, 1, 1, bar, DevicePalettes.Paper);
        }
    }
}
