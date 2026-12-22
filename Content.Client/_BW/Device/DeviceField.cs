// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Device;

/// <summary>
///     A line with a name on the left and its value on the right. Put controls inside to show them instead of a value.
/// </summary>
public sealed class DeviceField : BoxContainer
{
    private readonly Label _key;
    private readonly Label _value;

    public string? Key
    {
        get => _key.Text;
        set => _key.Text = value;
    }

    public string? Value
    {
        get => _value.Text;
        set
        {
            _value.Text = value;
            _value.Visible = value != null;
        }
    }

    /// <summary>Colour of the value, amber when not set.</summary>
    public Color? ValueColor
    {
        get => _value.FontColorOverride;
        set => _value.FontColorOverride = value;
    }

    public DeviceField()
    {
        Orientation = LayoutOrientation.Horizontal;
        SeparationOverride = 8;
        AddChild(_key = new Label { StyleClasses = { DeviceClass.Marking }, HorizontalExpand = true, VerticalAlignment = VAlignment.Center });
        AddChild(_value = new Label { StyleClasses = { DeviceClass.Readout }, VerticalAlignment = VAlignment.Center, Visible = false });
    }
}
