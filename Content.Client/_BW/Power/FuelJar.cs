// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Power;

/// <summary>
///     The bay of an antimatter engine with its fuel jar: a glass vessel held between two magnets, with the level behind
///     the bars of a cage. Without a jar the clamps hang over an empty seat.
/// </summary>
public sealed class FuelJar : Control
{
    /// <summary>From 0 to 1.</summary>
    public float Level;

    /// <summary>Whether there is a jar in the bay.</summary>
    public bool Inserted;

    /// <summary>The bay is latched while the engine takes fuel from the jar.</summary>
    public bool Latched;

    /// <summary>Height of the vessel inside.</summary>
    private const float Room = 36;

    private readonly Texture _magnet;
    private readonly Texture _jar;
    private readonly Texture _fluid;
    private readonly Texture _latch;

    public FuelJar()
    {
        var cache = IoCManager.Resolve<IResourceCache>();
        _magnet = cache.GetTexture(DeviceStylesheet.DeviceRoot / "magnet.png");
        _jar = cache.GetTexture(DeviceStylesheet.DeviceRoot / "jar.png");
        _fluid = cache.GetTexture(DeviceStylesheet.DeviceRoot / "jar_fluid.png");
        _latch = cache.GetTexture(DeviceStylesheet.DeviceRoot / "latch.png");
        HorizontalAlignment = HAlignment.Center;
        VerticalAlignment = VAlignment.Center;
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return DevicePen.Fit(60, 86, UIScale);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = DevicePen.Whole(handle, UIScale);
        pen.Rect(0, 0, 60, 86, DevicePalettes.Outline);
        pen.Rect(1, 1, 58, 84, DevicePalettes.Well);
        pen.Rect(0, 85, 60, 1, DevicePalettes.SteelDark);

        pen.Texture(_magnet, 6, 2);
        pen.Texture(_magnet, 6, 70);

        if (Inserted)
        {
            // It hangs in the field and never touches the lids.
            pen.Rect(17, 24, 26, 38, DevicePalettes.Bakelite);
            var filled = MathF.Round(Math.Clamp(Level, 0, 1) * Room);
            if (Level > 0)
                filled = Math.Max(1, filled);
            pen.Stretch(_fluid, 18, 25 + Room - filled, 24, filled);
            pen.Rect(18, 25 + Room - filled, 24, Math.Min(filled, 1), DevicePalettes.Accent);
            pen.Texture(_jar, 13, 17);
        }
        else
        {
            // The contacts of the seat.
            pen.Rect(20, 68, 4, 2, DevicePalettes.Copper);
            pen.Rect(28, 68, 4, 2, DevicePalettes.Copper);
            pen.Rect(36, 68, 4, 2, DevicePalettes.Copper);
        }

        // The latch over the lid of the jar.
        pen.Texture(_latch, Latched ? 9 : 2, 16);

        for (var i = 0; i <= 4; i++)
        {
            pen.Rect(51, 25 + i * 9, i % 2 == 0 ? 6 : 3, 1, DevicePalettes.TextDim);
        }
    }
}
