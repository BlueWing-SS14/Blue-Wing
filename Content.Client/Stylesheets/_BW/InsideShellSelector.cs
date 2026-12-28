// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.UserInterface.Controls;
using Robust.Client.UserInterface;

namespace Content.Client.Stylesheets;

/// <summary>
///     Matches a control mounted anywhere on one of the light device shells, but not one behind the glass of a screen.
///     The engine only lets content select direct children.
/// </summary>
public sealed class InsideShellSelector(Selector inner) : Selector
{
    private static readonly string[] Shells =
    [
        DeviceClass.Cabinet,
        DeviceClass.Machine,
        DeviceClass.Handheld,
        DeviceClass.Office,
    ];

    public override bool Matches(Control control)
    {
        if (!inner.Matches(control))
            return false;

        for (var parent = control.Parent; parent != null; parent = parent.Parent)
        {
            // What a screen shows is not printed on the shell.
            if (parent.HasStyleClass(DeviceClass.Screen) || parent.HasStyleClass(DeviceClass.Well))
                return false;

            if (parent is FancyWindow)
                return IsShell(parent);
        }

        return false;
    }

    public override StyleSpecificity CalculateSpecificity()
    {
        return inner.CalculateSpecificity() + new StyleSpecificity(0, 1, 1);
    }

    private static bool IsShell(Control window)
    {
        foreach (var shell in Shells)
        {
            if (window.HasStyleClass(shell))
                return true;
        }

        return false;
    }
}
