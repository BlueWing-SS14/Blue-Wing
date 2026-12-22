// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Client.Stylesheets;

/// <summary>
///     Style classes for parts of a device face, for windows that are laid out as equipment rather than forms.
/// </summary>
public static class DeviceClass
{
    /// <summary>Painted metal body with a bevel and screws, padded inside.</summary>
    public const string Housing = "DeviceHousing";

    /// <summary>A raised plate on a housing.</summary>
    public const string Plate = "DevicePlate";

    /// <summary>A display set into the panel, with scanlines.</summary>
    public const string Screen = "DeviceScreen";

    /// <summary>A plain recess.</summary>
    public const string Well = "DeviceWell";

    /// <summary>A dark title strip.</summary>
    public const string Nameplate = "DeviceNameplate";

    /// <summary>Small pixel lettering printed on the panel.</summary>
    public const string Marking = "DeviceMarking";

    /// <summary>Amber pixel text, for values on a screen.</summary>
    public const string Readout = "DeviceReadout";

    /// <summary>Green phosphor pixel text.</summary>
    public const string ReadoutGreen = "DeviceReadoutGreen";

    /// <summary>Large amber pixel text.</summary>
    public const string ReadoutBig = "DeviceReadoutBig";
}
