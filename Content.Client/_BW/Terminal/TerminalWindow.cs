// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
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
    private Vector2? _designedMinSize;
    private Control? _screen;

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

        _screen = Parent;
        if (_screen != null)
            _screen.OnResized += FitScreen;
        FitScreen();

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

        if (_screen != null)
            _screen.OnResized -= FitScreen;
        _screen = null;

        if (!_humming)
            return;

        _humming = false;
        UserInterfaceManager.GetUIController<TerminalHumUIController>().Stop();
    }

    /// <summary>
    ///     Consoles are large. On a small screen or with a large interface scale they shrink instead of hanging over the edges.
    /// </summary>
    private void FitScreen()
    {
        if (_screen is not { Size: { X: > 0, Y: > 0 } size })
            return;

        _designedMinSize ??= MinSize;
        MinSize = Vector2.Min(_designedMinSize.Value, size);
        MaxSize = size;
        // The window is about to be centered by this.
        Measure(Vector2Helpers.Infinity);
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
