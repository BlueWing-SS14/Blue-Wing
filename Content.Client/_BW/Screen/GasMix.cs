// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Shared.Atmos;

namespace Content.Client._BW.Screen;

/// <summary>
///     How every screen shows what the air is made of: gases always go in one order, and a trace is never written down as
///     nothing.
/// </summary>
public static class GasMix
{
    /// <summary>The smallest number that is still seen after rounding.</summary>
    private const float SmallestPercent = 0.1f;
    private const float SmallestAmount = 0.01f;

    public static List<(Gas Gas, float Amount, float Share)> Parts(IEnumerable<(Gas Gas, float Amount)> gases)
    {
        var present = gases.Where(gas => gas.Amount > 0).OrderBy(gas => gas.Gas).ToList();
        var total = present.Sum(gas => gas.Amount);
        return present.Select(gas => (gas.Gas, gas.Amount, gas.Amount / total)).ToList();
    }

    /// <summary>Numbers are written in the way of the current language, with its own decimal mark.</summary>
    public static string Percent(float share)
    {
        var percent = share * 100;
        return percent is > 0 and < SmallestPercent ? $"<{SmallestPercent:0.0} %" : $"{percent:0.0} %";
    }

    public static string Moles(float amount)
    {
        return amount is > 0 and < SmallestAmount
            ? Loc.GetString("bw-device-trace-moles", ("amount", $"{SmallestAmount:0.00}"))
            : Loc.GetString("bw-device-moles", ("amount", $"{amount:0.00}"));
    }
}
