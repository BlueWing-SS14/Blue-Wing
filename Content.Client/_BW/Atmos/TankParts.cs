// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Atmos;

/// <summary>
///     A cast collar with cut corners round the gauge of a tank.
/// </summary>
public sealed class TankCollar : PanelContainer
{
    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = DevicePen.Whole(handle, UIScale);
        var width = pen.Cells(Width);
        var height = pen.Cells(Height);
        const int cut = 9;
        for (var y = 0; y < height; y++)
        {
            var inset = Math.Max(0, cut - Math.Min(y, height - 1 - y));
            pen.Rect(inset, y, width - inset * 2, 1, DevicePalettes.Outline);
            if (y == 0 || y == height - 1)
                continue;

            pen.Rect(inset + 1, y, width - inset * 2 - 2, 1, y == 1 ? DevicePalettes.Paper : DevicePalettes.SteelDark);
            pen.Rect(inset + 1, y, 1, 1, DevicePalettes.Steel);
        }

        foreach (var x in new[] { 5, width - 8 })
        {
            foreach (var y in new[] { cut + 3, height - cut - 6 })
            {
                pen.Rect(x, y, 3, 3, DevicePalettes.Outline);
                pen.Rect(x, y, 2, 2, DevicePalettes.Steel);
            }
        }
    }
}

/// <summary>
///     A short brass tube between two parts, with an arrow the way the gas goes.
/// </summary>
public sealed class TankTube : Control
{
    private readonly Texture _tube;

    public TankTube()
    {
        _tube = IoCManager.Resolve<IResourceCache>().GetTexture(DeviceStylesheet.DeviceRoot / "tube.png");
        HorizontalAlignment = HAlignment.Center;
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return DevicePen.Fit(12, 8, UIScale);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = DevicePen.Whole(handle, UIScale);
        pen.Stretch(_tube, 1, 0, 10, 8);
        pen.Arrow(6, 1, Direction.South, DevicePalettes.Outline.WithAlpha(0.6f));
    }
}

/// <summary>
///     The quick coupling of a breathing mask: an empty socket, or a nut with the end of a hose.
/// </summary>
public sealed class MaskCoupling : Control
{
    public bool Connected;

    public MaskCoupling()
    {
        VerticalAlignment = VAlignment.Center;
        HorizontalAlignment = HAlignment.Center;
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return DevicePen.Fit(40, 24, UIScale);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var name = Connected ? "coupling_hose" : "coupling";
        var texture = IoCManager.Resolve<IResourceCache>().GetTexture(DeviceStylesheet.DeviceRoot / $"{name}.png");
        DevicePen.Whole(handle, UIScale).Texture(texture, 0, 0);
    }
}
