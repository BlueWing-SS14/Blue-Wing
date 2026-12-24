// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Client._BW.Screen;

/// <summary>
///     Time for a digital display. The format changes with the length, so the units always go with the figures.
/// </summary>
public static class ScreenTime
{
    public static (string Value, string Unit) Format(TimeSpan time)
    {
        if (time < TimeSpan.Zero)
            time = TimeSpan.Zero;

        if (time.TotalMinutes < 1)
        {
            // Cut and not rounded, 59.999 is not a minute yet.
            var hundredths = (int) (time.TotalMilliseconds / 10);
            return ($"{hundredths / 100f:00.00}", Loc.GetString("bw-device-time-seconds"));
        }

        return time.TotalHours < 1
            ? ($"{time.Minutes:00}:{time.Seconds:00}", Loc.GetString("bw-device-time-minutes"))
            : ($"{(int) time.TotalHours:00}:{time.Minutes:00}", Loc.GetString("bw-device-time-hours"));
    }
}
