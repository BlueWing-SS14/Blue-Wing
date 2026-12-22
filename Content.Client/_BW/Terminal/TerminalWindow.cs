// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Pinpointer.UI;
using Content.Client.Stylesheets;
using Content.Client.UserInterface.Controls;
using Content.Shared.CCVar;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;

namespace Content.Client._BW.Terminal;

/// <summary>
///     A station console window: a monitor with everything on its screen drawn by <see cref="TerminalStylesheet"/>.
/// </summary>
[Virtual]
public class TerminalWindow : FancyWindow
{
    private readonly TerminalPowerOn _powerOn;
    private bool _humming;

    /// <summary>
    ///     Whether the screen turns on when the window opens and hums while it is on. Off for forms and dialogs that a running console opens.
    /// </summary>
    public bool PowersOn { get; set; } = true;

    public TerminalWindow()
    {
        Stylesheet = TerminalStylesheet.Name;

        // Above the case, which is the first child, and below everything else.
        var glass = new TerminalGlass();
        AddChild(glass);
        glass.SetPositionInParent(1);

        _powerOn = new TerminalPowerOn(ContentsContainer);
        AddChild(_powerOn);
    }

    protected override void Opened()
    {
        base.Opened();
        StyleParts(this);

        if (!PowersOn)
            return;

        if (!_humming)
        {
            _humming = true;
            UserInterfaceManager.GetUIController<TerminalHumUIController>().Start();
        }

        if (!IoCManager.Resolve<IConfigurationManager>().GetCVar(CCVars.ReducedMotion))
            _powerOn.Play();
    }

    protected override void ExitedTree()
    {
        base.ExitedTree();

        if (!_humming)
            return;

        _humming = false;
        UserInterfaceManager.GetUIController<TerminalHumUIController>().Stop();
    }

    /// <summary>
    ///     Parts that style rules do not reach. Dropdown lists open outside of the window, maps draw themselves.
    /// </summary>
    private void StyleParts(Control control)
    {
        if (control is OptionButton { OptionsScroll.Parent: { } popup })
            popup.Stylesheet = ((Control) this).Stylesheet;
        else if (control is NavMapControl map)
            map.SetColors(TerminalPalette.Dim, TerminalPalette.GlassHover);

        foreach (var child in control.Children)
        {
            StyleParts(child);
        }
    }
}
