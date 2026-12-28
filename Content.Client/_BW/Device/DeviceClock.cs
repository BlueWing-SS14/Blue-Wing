// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Device;

/// <summary>
///     A counter of the time that is left, with a plate above telling until what. A blind covers it when the time does
///     not run.
/// </summary>
public sealed class DeviceClock : BoxContainer
{
    private readonly Label _caption;
    private readonly DeviceShutter _shutter;
    private readonly DeviceDrum _drum;

    public int Digits
    {
        get => _drum.Digits;
        set => _drum.Digits = value;
    }

    public DeviceClock()
    {
        Orientation = LayoutOrientation.Vertical;
        SeparationOverride = 3;
        AddChild(_caption = new Label { StyleClasses = { DeviceClass.Marking }, HorizontalAlignment = HAlignment.Center });
        AddChild(_shutter = new DeviceShutter());
        _shutter.AddChild(_drum = new DeviceDrum { Digits = 3 });
    }

    public void Run(string caption, double left)
    {
        _caption.Text = caption;
        _drum.Value = (float) Math.Clamp(Math.Ceiling(left), 0, Math.Pow(10, Digits) - 1);
        _shutter.Closed = false;
    }

    public void Stop(string caption, string state)
    {
        _caption.Text = caption;
        _shutter.Text = state;
        _shutter.Closed = true;
    }
}
