// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Terminal;

/// <summary>
///     The last line of a console: a slogan and a firmware version.
/// </summary>
public sealed class TerminalFooter : BoxContainer
{
    private readonly Label _left = new() { StyleClasses = { TerminalClass.Hint }, HorizontalExpand = true, ClipText = true };
    private readonly Label _right = new() { StyleClasses = { TerminalClass.Hint } };

    public string? Left
    {
        get => _left.Text;
        set => _left.Text = value;
    }

    public string? Right
    {
        get => _right.Text;
        set => _right.Text = value;
    }

    public TerminalFooter()
    {
        Orientation = LayoutOrientation.Horizontal;
        SeparationOverride = 12;
        AddChild(_left);
        AddChild(_right);
    }
}
