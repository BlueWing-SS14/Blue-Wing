// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Device;

/// <summary>
///     A share of the whole as a row of lamps, for devices without a screen.
/// </summary>
public sealed class DeviceLampRow : BoxContainer
{
    private const int Count = 10;

    /// <summary>
    ///     From 0 to 1. Anything above zero lights the first lamp, only a full one lights the last.
    /// </summary>
    public void SetLevel(float level, DeviceLampState color)
    {
        var lit = level <= 0 ? 0 : Math.Clamp((int) MathF.Floor(level * Count + 0.001f), 1, Count);
        for (var i = 0; i < Count; i++)
        {
            ((DeviceLamp) GetChild(i)).State = i < lit ? color : DeviceLampState.Off;
        }
    }

    public DeviceLampRow()
    {
        Orientation = LayoutOrientation.Horizontal;
        SeparationOverride = 0;
        for (var i = 0; i < Count; i++)
        {
            AddChild(new DeviceLamp());
        }
    }
}
