// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Device;

public enum DeviceLampState : byte
{
    Off,
    Green,
    Amber,
    Red,
}

/// <summary>
///     A signal lamp. Always goes with a word next to it, colour alone is not enough for everyone.
/// </summary>
public sealed class DeviceLamp : TextureRect
{
    private DeviceLampState _state;

    public DeviceLampState State
    {
        get => _state;
        set
        {
            _state = value;
            var name = value switch
            {
                DeviceLampState.Green => "led_on.png",
                DeviceLampState.Amber => "led_amber.png",
                DeviceLampState.Red => "led_red.png",
                _ => "led_off.png",
            };
            Texture = IoCManager.Resolve<IResourceCache>().GetTexture(DeviceStylesheet.DeviceRoot / name);
        }
    }

    public DeviceLamp()
    {
        SetSize = new Vector2(20, 20);
        VerticalAlignment = VAlignment.Center;
        State = DeviceLampState.Off;
    }
}
