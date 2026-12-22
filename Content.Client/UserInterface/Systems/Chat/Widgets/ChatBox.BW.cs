// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Content.Shared.Chat;
using Robust.Client.Graphics;

namespace Content.Client.UserInterface.Systems.Chat.Widgets;

public partial class ChatBox
{
    /// <summary>
    ///     Keeps every channel in view as a row of keys above the input line. For chats with room to spare.
    /// </summary>
    public bool ShowChannels
    {
        get => Channels.Visible;
        set => Channels.Visible = value;
    }

    /// <summary>
    ///     Whether the chat is a monitor of its own. Off inside of a window that already is one.
    /// </summary>
    public bool Framed
    {
        get => Glass.Visible;
        set
        {
            Glass.Visible = value;
            ChatWindowPanel.PanelOverride = value ? null : new StyleBoxEmpty();
            Screen.Margin = value ? new Thickness(14, 12, 12, 12) : default;
        }
    }

    protected override void EnteredTree()
    {
        base.EnteredTree();

        // Game screens are built before the stylesheets are, so not in the constructor.
        if (Stylesheet == null
            && IoCManager.Resolve<IStylesheetManager>().TryGetStylesheet(TerminalStylesheet.Name, out var sheet))
            Stylesheet = sheet;
    }

    private void InitializeTerminal()
    {
        Channels.Select(SelectedChannel);
        Channels.OnChannelPressed += SafelySelectChannel;
        ChatInput.ChannelSelector.OnChannelSelect += Channels.Select;
    }
}
