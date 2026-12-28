// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Terminal;

/// <summary>
///     A short word that can be shown in reverse, dark on light, the way old terminals marked what matters.
/// </summary>
public sealed class TerminalMark : Label
{
    private bool _reversed;

    public bool Reversed
    {
        get => _reversed;
        set
        {
            _reversed = value;
            FontColorOverride = value ? TerminalPalette.Glass : TerminalPalette.Bright;
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        if (_reversed)
            handle.DrawRect(new UIBox2(-4 * UIScale, 0, PixelWidth + 4 * UIScale, PixelHeight), TerminalPalette.Dim);

        base.Draw(handle);
    }
}
