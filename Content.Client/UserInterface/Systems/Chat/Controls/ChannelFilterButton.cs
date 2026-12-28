
namespace Content.Client.UserInterface.Systems.Chat.Controls;

public sealed class ChannelFilterButton : ChatPopupButton<ChannelFilterPopup>
{
    private readonly ChatUIController _chatUIController;

    public ChannelFilterButton()
    {
        _chatUIController = UserInterfaceManager.GetUIController<ChatUIController>();
        Text = Loc.GetString("bw-terminal-chat-filter"); // BW

        _chatUIController.FilterableChannelsChanged += Popup.SetChannels;
        _chatUIController.UnreadMessageCountsUpdated += Popup.UpdateUnread;
        Popup.SetChannels(_chatUIController.FilterableChannels);
    }

    protected override UIBox2 GetPopupPosition()
    {
        return PlacePopup(alignRight: true); // BW
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
            return;

        _chatUIController.FilterableChannelsChanged -= Popup.SetChannels;
        _chatUIController.UnreadMessageCountsUpdated -= Popup.UpdateUnread;
    }
}
