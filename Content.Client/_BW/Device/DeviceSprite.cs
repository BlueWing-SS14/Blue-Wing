// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Stylesheets;
using Content.Client.Resources;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Device;

/// <summary>
///     A drawn part that keeps its squares even at any scale of the interface, unlike a <c>TextureRect</c>.
/// </summary>
[Virtual]
public class DeviceSprite : Control
{
    private Texture? _texture;

    /// <summary>Name of a file with the textures of devices, without its extension.</summary>
    protected string Sprite
    {
        set
        {
            _texture = IoCManager.Resolve<IResourceCache>().GetTexture(DeviceStylesheet.DeviceRoot / $"{value}.png");
            InvalidateMeasure();
        }
    }

    protected DeviceSprite()
    {
    }

    public DeviceSprite(string sprite)
    {
        Sprite = sprite;
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return _texture == null
            ? Vector2.Zero
            : DevicePen.Fit(_texture.Width / DevicePen.Cell, _texture.Height / DevicePen.Cell, UIScale);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (_texture != null)
            DevicePen.Whole(handle, UIScale).Texture(_texture, 0, 0);
    }
}
