using System.Numerics; // BW
using Content.Client.Stylesheets; // BW
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;

namespace Content.Client.UserInterface.Systems.Chat.Controls;

// NO MORE FUCKING COPY PASTING THIS SHIT

/// <summary>
/// Base class for button that toggles a popup-window.
/// Base type of <see cref="ChannelFilterButton"/> and <see cref="ChannelSelectorButton"/>.
/// </summary>
public abstract class ChatPopupButton<TPopup> : Button
    where TPopup : Popup, new()
{
    private readonly IGameTiming _gameTiming;

    public readonly TPopup Popup;

    private const float PopupGap = 6; // BW

    private uint _frameLastPopupChanged;

    protected ChatPopupButton()
    {
        _gameTiming = IoCManager.Resolve<IGameTiming>();

        ToggleMode = true;
        OnToggled += OnButtonToggled;

        Popup = UserInterfaceManager.CreatePopup<TPopup>();
        Popup.OnVisibilityChanged += OnPopupVisibilityChanged;
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        // If you try to close the popup by clicking on the button again the following would happen:
        // The UI system would see that you clicked outside a popup, and would close it.
        // Because of the above logic, that sets the button to UNPRESSED.
        // THEN, it would propagate the keyboard event to us, the chat selector...
        // And we would become pressed again.
        // As a workaround, we check the frame the popup was last dismissed (above)
        // and don't allow changing it again this frame.
        if (_frameLastPopupChanged == _gameTiming.CurFrame)
            return;

        base.KeyBindDown(args);
    }

    protected abstract UIBox2 GetPopupPosition();

    // BW start
    /// <summary>
    ///     A place for the popup under the button, or above it when there is no room below.
    /// </summary>
    protected UIBox2 PlacePopup(bool alignRight)
    {
        // A closed popup is unstyled and measures as empty, its contents do not.
        Popup.ForceRunStyleUpdate();
        var content = Popup.GetChild(0);
        content.Measure(Vector2Helpers.Infinity);
        var size = content.DesiredSize;
        var left = alignRight ? GlobalPosition.X + Width - size.X : GlobalPosition.X;
        var top = GlobalPosition.Y + Height + PopupGap;
        if (top + size.Y > UserInterfaceManager.ModalRoot.Height)
            top = GlobalPosition.Y - size.Y - PopupGap;

        return UIBox2.FromDimensions(new Vector2(left, top), size);
    }
    // BW end

    private void OnButtonToggled(ButtonToggledEventArgs args)
    {
        if (args.Pressed)
        {
            // BW start: popups open outside of the chat and miss its stylesheet
            if (Popup.Stylesheet == null
                && IoCManager.Resolve<IStylesheetManager>().TryGetStylesheet(TerminalStylesheet.Name, out var sheet))
                Popup.Stylesheet = sheet;
            // BW end
            Popup.Open(GetPopupPosition());
        }
        else
        {
            Popup.Close();
        }
    }

    private void OnPopupVisibilityChanged(Control control)
    {
        // If the popup gets closed (e.g. by clicking anywhere else on the screen)
        // We clear the button pressed state.

        Pressed = control.Visible;
        _frameLastPopupChanged = _gameTiming.CurFrame;
    }
}
