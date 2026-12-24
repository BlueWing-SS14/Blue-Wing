// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Device;

/// <summary>
///     A lamp with an engraved word. Mechanical devices tell their state by which lamp is lit, the words never change.
/// </summary>
public sealed class DeviceSign : BoxContainer
{
    private readonly DeviceLamp _lamp;
    private readonly Label _label;

    public DeviceLampState State
    {
        get => _lamp.State;
        set => _lamp.State = value;
    }

    public string? Text
    {
        get => _label.Text;
        set => _label.Text = value;
    }

    public DeviceSign()
    {
        Orientation = LayoutOrientation.Horizontal;
        SeparationOverride = 6;
        AddChild(_lamp = new DeviceLamp());
        AddChild(_label = new Label { StyleClasses = { DeviceClass.Marking }, VerticalAlignment = VAlignment.Center });
    }
}
