// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Shared.Power;

namespace Content.Client._BW.Power;

/// <summary>
///     What the panels of big batteries have in common.
/// </summary>
public static class BatteryPanels
{
    /// <summary>Longer than this is not worth counting, the flow is almost even.</summary>
    private const double LongestMinutes = 1000;

    public static string VoltageName(Voltage voltage)
    {
        return Loc.GetString(voltage switch
        {
            Voltage.High => "bw-device-voltage-high",
            Voltage.Medium => "bw-device-voltage-medium",
            _ => "bw-device-voltage-low",
        });
    }

    public static DeviceLampState ChargeLamp(BatteryBuiState state)
    {
        return state.Charge > state.Capacity * 0.2f ? DeviceLampState.Green : DeviceLampState.Red;
    }

    /// <summary>
    ///     Shows the minutes until the battery is full or empty, or shuts the counter when nothing changes.
    /// </summary>
    public static void SetClock(DeviceClock clock, BatteryBuiState state, float delta)
    {
        var caption = Loc.GetString(delta > 0 ? "bw-device-clock-full" : "bw-device-clock-empty");
        var seconds = delta > 0
            ? (state.Capacity - state.Charge) / (state.Efficiency * delta)
            : delta < 0 ? state.Charge / -delta : double.PositiveInfinity;

        if (double.IsFinite(seconds) && seconds / 60 < LongestMinutes)
            clock.Run(caption, seconds / 60);
        else
            clock.Stop(Loc.GetString("bw-device-clock-time"), Loc.GetString(state.CurrentSupply > 0 ? "bw-device-clock-balance" : "bw-device-clock-idle"));
    }
}
