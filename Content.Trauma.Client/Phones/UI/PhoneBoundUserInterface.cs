// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Shared.Phones.Components;

namespace Content.Trauma.Client.Phones.UI;

public sealed partial class PhoneBoundUserInterface : BoundUserInterface
{
    private PhoneMenu? _menu;

    public PhoneBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _menu = this.CreateWindow<PhoneMenu>();
        // BW start
        if (EntMan.TryGetComponent(Owner, out RotaryPhoneComponent? phone))
            _menu.SetOwnNumber(phone.PhoneNumber);
        // BW end

        _menu.OnKeypadButtonPressed += i =>
        {
            _menu.Number += i.ToString(); // BW: the window counts the digits
            SendPredictedMessage(new PhoneKeypadMessage(i));
        };
        _menu.OnEnterButtonPressed += () => SendPredictedMessage(new PhoneDialedMessage());
        _menu.OnClearButtonPressed += () =>
        {
            SendPredictedMessage(new PhoneKeypadClearMessage());
            _menu.Number = string.Empty; // BW
        };

        _menu.OnPhoneBookButtonPressed += i =>
        {
            SendPredictedMessage(new PhoneBookPressedMessage(i));
            _menu.Number = i.ToString(); // BW
        };
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        if (_menu == null || state is not GoobPhoneBuiState s)
            return;

        Refresh(s);
    }

    private void Refresh(GoobPhoneBuiState state)
    {
        if (_menu == null)
            return;

        _menu.ClearPhoneBook();

        foreach (var phone in state.Phones)
        {
            _menu.AddPhoneBookLabel(
                phone.Name,
                phone.Category,
                phone.Number
            );
        }
    }
}
