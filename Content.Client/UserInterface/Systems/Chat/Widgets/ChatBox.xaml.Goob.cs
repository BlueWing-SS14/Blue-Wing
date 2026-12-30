using System.Linq;
using Content.Shared.Chat;

namespace Content.Client.UserInterface.Systems.Chat.Widgets;

public partial class ChatBox
{
    private void UpdateCoalescence(bool value)
    {
        _coalescence = value;
        Repopulate();

        foreach (var child in Contents.Children.ToArray())
        {
            if (child.Name != "_v_scroll")
            {
                Contents.RemoveChild(child);
            }
        }
    }

    // BW start: the line it would merge into is gone after a clear, merging anyway throws
    private void ResetCoalescence()
    {
        _translationSlots.Clear();
        _lastLine = null;
        _lastLineRepeatCount = 0;
    }
    // BW end

        public void Repopulate()
        {
            Contents.Clear();
            ResetCoalescence(); // BW

            // Goobstation start
            foreach (var child in Contents.Children.ToArray())
            {
                if (child.Name != "_v_scroll")
                {
                    Contents.RemoveChild(child);
                }
            }
            // Goobstation end

            foreach (var message in _controller.History)
            {
                OnMessageAdded(message.Item2);
            }
        }

        private void OnChannelFilter(ChatChannel channel, bool active)
        {
            Contents.Clear();
            ResetCoalescence(); // BW

            // Goobstation start
            foreach (var child in Contents.Children.ToArray())
            {
                if (child.Name != "_v_scroll")
                {
                    Contents.RemoveChild(child);
                }
            }
            // Goobstation end

            foreach (var message in _controller.History)
            {
                OnMessageAdded(message.Item2);
            }

            if (active)
            {
                _controller.ClearUnfilteredUnreads(channel);
            }
        }
}
