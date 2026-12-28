// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Content.Shared.Chat;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client.UserInterface.Systems.Chat.Controls;

/// <summary>
///     Every channel the player can talk in as a row of keys, with the selected one lit.
/// </summary>
public sealed class ChannelRow : Control
{
    private readonly ChatUIController _controller;
    private readonly WrapContainer _keys = new() { SeparationOverride = 4, CrossSeparationOverride = 4 };
    private ChatSelectChannel _selected;

    public event Action<ChatSelectChannel>? OnChannelPressed;

    public ChannelRow()
    {
        AddChild(_keys);
        _controller = UserInterfaceManager.GetUIController<ChatUIController>();
    }

    public void Select(ChatSelectChannel channel)
    {
        _selected = channel;
        foreach (var child in _keys.Children)
        {
            if (child is ChannelSelectorItemButton key)
                key.SetSelected(key.Channel == channel);
        }
    }

    protected override void EnteredTree()
    {
        base.EnteredTree();
        _controller.SelectableChannelsChanged += SetChannels;
        SetChannels(_controller.SelectableChannels);
    }

    protected override void ExitedTree()
    {
        base.ExitedTree();
        _controller.SelectableChannelsChanged -= SetChannels;
    }

    private void SetChannels(ChatSelectChannel channels)
    {
        _keys.RemoveAllChildren();
        foreach (var channel in ChannelSelectorPopup.ChannelSelectorOrder)
        {
            if ((channels & channel) == 0)
                continue;

            var key = new ChannelSelectorItemButton(channel);
            key.AddStyleClass(StyleClass.ButtonSmall);
            key.OnPressed += _ => OnChannelPressed?.Invoke(channel);
            _keys.AddChild(key);
        }

        Select(_selected);
    }
}
