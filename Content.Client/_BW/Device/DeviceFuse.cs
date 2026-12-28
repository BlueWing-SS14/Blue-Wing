// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Device;

/// <summary>
///     A ceramic fuse in brass clamps with its rating fired into the glaze.
/// </summary>
public sealed class DeviceFuse : Control
{
    private readonly Texture _texture;
    private readonly Font _font;

    public string Text = string.Empty;

    public DeviceFuse()
    {
        var cache = IoCManager.Resolve<IResourceCache>();
        _texture = cache.GetTexture(DeviceStylesheet.DeviceRoot / "fuse.png");
        _font = cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        HorizontalAlignment = HAlignment.Center;
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return DevicePen.Fit(62, 18, UIScale);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = DevicePen.Whole(handle, UIScale);
        pen.Texture(_texture, 0, 0);
        pen.Text(_font, Text, _texture.Width / DevicePen.Cell / 2, _texture.Height / DevicePen.Cell / 2 - 0.5f, DevicePalettes.DialInk);
    }
}
