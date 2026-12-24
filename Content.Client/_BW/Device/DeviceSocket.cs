// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Device;

/// <summary>
///     A big signal lamp in a steel socket with an engraved word under it.
/// </summary>
public sealed class DeviceSocket : BoxContainer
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

    public DeviceSocket()
    {
        Orientation = LayoutOrientation.Vertical;
        SeparationOverride = 2;
        var socket = new Control { SetSize = new Vector2(36, 36), HorizontalAlignment = HAlignment.Center };
        socket.AddChild(new TextureRect
        {
            Texture = IoCManager.Resolve<IResourceCache>().GetTexture(DeviceStylesheet.DeviceRoot / "lamp_socket.png"),
        });
        socket.AddChild(_lamp = new DeviceLamp { HorizontalAlignment = HAlignment.Center });
        AddChild(socket);
        AddChild(_label = new Label { StyleClasses = { DeviceClass.Marking }, HorizontalAlignment = HAlignment.Center });
    }
}
