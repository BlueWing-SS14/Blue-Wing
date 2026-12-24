// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Device;

/// <summary>
///     A knife switch for the main power of a machine. A toggle button: pressed means closed, the handle is up.
/// </summary>
public sealed class DeviceBreaker : BaseButton
{
    private readonly Texture _on;
    private readonly Texture _off;
    private readonly Texture _hasp;

    /// <summary>A strap with a padlock over the handle, for those who have no access.</summary>
    public bool Locked;

    public DeviceBreaker()
    {
        var cache = IoCManager.Resolve<IResourceCache>();
        _on = cache.GetTexture(DeviceStylesheet.DeviceRoot / "breaker_on.png");
        _off = cache.GetTexture(DeviceStylesheet.DeviceRoot / "breaker_off.png");
        _hasp = cache.GetTexture(DeviceStylesheet.DeviceRoot / "hasp.png");

        ToggleMode = true;
        // The switch has a sound of its own.
        MuteSounds = true;
        MouseFilter = MouseFilterMode.Stop;
        SetSize = new Vector2(_on.Width, _on.Height);
        HorizontalAlignment = HAlignment.Center;
        VerticalAlignment = VAlignment.Center;

        OnPressed += _ => UserInterfaceManager.GetUIController<DeviceSoundUIController>().Play(DeviceSound.Breaker);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var light = Disabled ? 0.55f : IsHovered ? 1.15f : 1f;
        handle.DrawTextureRect(Pressed ? _on : _off, PixelSizeBox, new Color(light, light, light));

        // It keeps the handle where it is.
        if (Locked)
            new DevicePen(handle, UIScale).Texture(_hasp, 0, Pressed ? 8 : 22);
    }
}
