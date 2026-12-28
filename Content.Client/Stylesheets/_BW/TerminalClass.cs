// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Client.Stylesheets;

/// <summary>
///     Style classes for windows on the <see cref="TerminalStylesheet"/>.
/// </summary>
public static class TerminalClass
{
    /// <summary>Bright text: section titles and names.</summary>
    public const string Title = "TerminalTitle";

    /// <summary>Dim text: what a value means.</summary>
    public const string Key = "TerminalKey";

    /// <summary>Bright text: the value itself.</summary>
    public const string Value = "TerminalValue";

    /// <summary>Dim text: hints and empty lists.</summary>
    public const string Hint = "TerminalHint";

    /// <summary>Amber text.</summary>
    public const string Warning = "TerminalWarning";

    /// <summary>Red text.</summary>
    public const string Danger = "TerminalDanger";

    /// <summary>Double-size text for the one value a console is about.</summary>
    public const string Big = "TerminalBig";

    /// <summary>A panel with a thin rule below, for rows of a table.</summary>
    public const string Row = "TerminalRow";

    /// <summary>A panel that looks like an input field, to put a multi-line one on.</summary>
    public const string Input = "TerminalInput";

    /// <summary>A key without an outline, laid under a row of a list.</summary>
    public const string ListKey = "TerminalListKey";

    /// <summary>A key of a list that is the chosen one.</summary>
    public const string Selected = "TerminalSelected";

    /// <summary>A plain outlined panel.</summary>
    public const string Block = "TerminalBlock";
}
