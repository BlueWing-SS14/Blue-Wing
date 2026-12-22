// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Content.Shared.Chat;
using Content.Trauma.Common.CollectiveMind;

namespace Content.Client.UserInterface.Systems.Chat.Controls;
public sealed partial class ChannelSelectorButton
{
    public void UpdateChannelSelectButton(ChatSelectChannel channel, Shared.Radio.RadioChannelPrototype? radio, CollectiveMindPrototype? collectiveMind = null)
    {
        // BW start: a prompt in the colour of the channel, tinting the whole key would mud it
        var (name, color) = radio != null
            ? (Loc.GetString(radio.Name), radio.Color)
            : collectiveMind != null
                ? (Loc.GetString(collectiveMind.Name), collectiveMind.Color)
                : (ChannelSelectorName(channel), ChannelSelectColor(channel));

        Text = Loc.GetString("bw-terminal-chat-prompt", ("channel", name));
        Label.FontColorOverride = TerminalPalette.Readable(color);
        // BW end
    }
}
