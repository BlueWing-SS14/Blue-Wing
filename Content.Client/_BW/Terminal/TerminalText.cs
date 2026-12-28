// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace Content.Client._BW.Terminal;

/// <summary>
///     Wrapping text for consoles. Takes the markup that windows already use, drops the tags that change the font and
///     moves colours over to <see cref="TerminalPalette"/>.
/// </summary>
/// <remarks>
///     The setters hide the ones of <see cref="RichTextLabel"/>, and <c>SetMarkup</c> hides the extension method,
///     so putting this control into a layout is enough and the code of the window stays as it is.
/// </remarks>
public sealed class TerminalText : RichTextLabel
{
    private FormattedMessage? _source;
    private Color _textColor = TerminalPalette.Text;

    /// <summary>Colour of text that has no colour of its own.</summary>
    public Color TextColor
    {
        get => _textColor;
        set
        {
            _textColor = value;
            if (_source != null)
                SetMessage(_source);
        }
    }

    public new string? Text
    {
        get => _source?.ToMarkup();
        set => SetMessage(FormattedMessage.FromMarkupPermissive(value ?? string.Empty));
    }

    public void SetMarkup(string markup)
    {
        SetMessage(FormattedMessage.FromMarkupOrThrow(markup));
    }

    public void SetMarkupPermissive(string markup)
    {
        SetMessage(FormattedMessage.FromMarkupPermissive(markup));
    }

    public new void SetMessage(string message, Color? defaultColor = null)
    {
        SetMessage(FormattedMessage.FromUnformatted(message));
    }

    public new void SetMessage(FormattedMessage message, Color? defaultColor = null)
    {
        _source = message;
        base.SetMessage(ToTerminal(message), tagsAllowed: null, TextColor);
    }

    private static FormattedMessage ToTerminal(FormattedMessage message)
    {
        var result = new FormattedMessage();
        foreach (var node in message.Nodes)
        {
            if (node.Name == null)
                result.AddText(node.Value.StringValue ?? string.Empty);
            else if (node.Name is "bold" or "italic" or "bolditalic" or "font" or "head" or "mono")
                continue;
            else if (node.Closing)
                result.Pop();
            else if (node.Name == "color" && node.Value.TryGetColor(out var color))
                result.PushColor(TerminalPalette.FromMarkup(color.Value));
            else
                result.PushTag(node);
        }

        return result;
    }
}
