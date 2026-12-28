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
public sealed class DeviceLamp : DeviceSprite
{
    private DeviceLampState _state;

    public DeviceLampState State
    {
        get => _state;
        set
        {
            _state = value;
            Sprite = value switch
            {
                DeviceLampState.Green => "led_on",
                DeviceLampState.Amber => "led_amber",
                DeviceLampState.Red => "led_red",
                _ => "led_off",
            };
        }
    }

    public DeviceLamp()
    {
        VerticalAlignment = VAlignment.Center;
        State = DeviceLampState.Off;
    }
}
