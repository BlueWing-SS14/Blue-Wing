// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Device;

/// <summary>
///     A share of the whole as a row of blocks on a digital screen.
/// </summary>
public sealed class DeviceSegments : Control
{
    private const float BlockWidth = 8;
    private const float Gap = 2;

    /// <summary>From 0 to 1.</summary>
    public float Level { get; set; }

    public DeviceSegments()
    {
        MinHeight = 10;
        HorizontalExpand = true;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var count = (int) ((Width + Gap) / (BlockWidth + Gap));
        var lit = float.IsFinite(Level) ? Math.Clamp(Level, 0, 1) * count : 0;
        for (var i = 0; i < count; i++)
        {
            // Anything above zero lights the first block.
            var on = i < MathF.Round(lit) || i == 0 && lit > 0;
            handle.DrawRect(UIBox2.FromDimensions(i * (BlockWidth + Gap) * UIScale, 0, BlockWidth * UIScale, PixelHeight),
                on ? DevicePalettes.Phosphor : DevicePalettes.PhosphorDim.WithAlpha(0.35f));
        }
    }
}
