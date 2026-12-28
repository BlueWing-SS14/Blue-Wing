using System.Numerics;
using Content.Client.UserInterface.Systems.Chat.Controls;
using Robust.Client.UserInterface;

namespace Content.Client._RW.UserInterface.Systems.Chat.Controls;

public sealed partial class EmojiPickerButton : ChatPopupButton<EmojiPickerPopup>
{
    [Dependency] private IUserInterfaceManager _uiManager = default!;

    private const float PopupMargin = 8f;

    public event Action<string>? OnEmojiPicked;

    public EmojiPickerButton()
    {
        IoCManager.InjectDependencies(this);

        ToolTip = Loc.GetString("hud-chatbox-emoji-button-tooltip");
        Text = Loc.GetString("bw-terminal-chat-emoji"); // BW: a picture made the input row taller
        Popup.OnEmojiPicked += HandleEmojiPicked;
    }

    protected override UIBox2 GetPopupPosition()
    {
        var globalPos = GlobalPosition;
        var rootSize = _uiManager.RootControl.Size;
        var popupWidth = Popup.CustomWidth;
        var popupHeight = EmojiPickerPopup.PopupHeight;

        var preferredX = globalPos.X + Size.X - popupWidth;
        var maxX = Math.Max(0f, rootSize.X - popupWidth);
        var x = Math.Clamp(preferredX, 0f, maxX);
        // BW start: the chat is at the top of the screen, do not cover it
        var y = globalPos.Y - popupHeight - PopupMargin;
        if (y < 0f)
            y = Math.Min(globalPos.Y + Size.Y + PopupMargin, Math.Max(0f, rootSize.Y - popupHeight));
        // BW end

        return UIBox2.FromDimensions(
            new Vector2(x, y),
            new Vector2(popupWidth, popupHeight));
    }

    public void SetAvailable(bool available)
    {
        Visible = available;
        Disabled = !available;

        if (!available && Popup.Visible)
            Popup.Close();
    }

    private void HandleEmojiPicked(string emoji)
    {
        Popup.Close();
        OnEmojiPicked?.Invoke(emoji);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            Popup.OnEmojiPicked -= HandleEmojiPicked;
    }
}
