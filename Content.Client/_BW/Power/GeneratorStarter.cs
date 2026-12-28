// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Power;

/// <summary>
///     The starter of an engine: a black button in a steel collar with a plunger beside it, that rises while the engine
///     is being cranked. A strap with a spanner on it covers the button until the machine is bolted to the floor.
/// </summary>
public sealed class GeneratorStarter : BaseButton
{
    private readonly Texture _ring;
    private readonly Texture _button;
    private readonly Texture _wrench;

    /// <summary>How far the start has got, from 0 to 1. Zero when nobody cranks.</summary>
    public float Progress;

    public bool Running;
    public bool Strapped;

    public GeneratorStarter()
    {
        var cache = IoCManager.Resolve<IResourceCache>();
        _ring = cache.GetTexture(DeviceStylesheet.DeviceRoot / "starter_ring.png");
        _button = cache.GetTexture(DeviceStylesheet.DeviceRoot / "starter_button.png");
        _wrench = cache.GetTexture(DeviceStylesheet.DeviceRoot / "wrench.png");
        MouseFilter = MouseFilterMode.Stop;
        HorizontalAlignment = HAlignment.Center;
        VerticalAlignment = VAlignment.Center;
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return DevicePen.Fit(54, 40, UIScale);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = DevicePen.Whole(handle, UIScale);
        pen.Texture(_ring, 1, 1);
        var sunk = Running || Progress > 0 || DrawMode == DrawModeEnum.Pressed;
        var light = sunk ? 0.65f : IsHovered && !Disabled ? 1.25f : 1f;
        pen.Texture(_button, 7, sunk ? 8 : 6, new Color(light, light, light));

        // The plunger in its guide.
        pen.Part(43, 1, 9, 38, DevicePalettes.Bakelite, DevicePalettes.SteelDark);
        pen.Rect(47, 4, 1, 32, DevicePalettes.SteelDark);
        for (var i = 0; i <= 4; i++)
        {
            pen.Rect(40, 6 + i * 7, 2, 1, DevicePalettes.TextDim);
        }

        var top = MathF.Round(MathHelper.Lerp(31, 4, Running ? 1 : Math.Clamp(Progress, 0, 1)));
        pen.Rect(46, top, 3, 37 - top, DevicePalettes.Steel);
        pen.Part(44, top, 7, 5, DevicePalettes.HandleRed, DevicePalettes.HandleRedLight);

        if (!Strapped)
            return;

        pen.Part(0, 11, 40, 18, DevicePalettes.BandEngineering, DevicePalettes.CopperLight);
        pen.Rect(3, 19, 2, 2, DevicePalettes.Outline);
        pen.Rect(35, 19, 2, 2, DevicePalettes.Outline);
        pen.Texture(_wrench, 13, 13);
    }
}
