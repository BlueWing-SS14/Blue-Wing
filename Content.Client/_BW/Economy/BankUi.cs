using Content.Client.UserInterface.Fragments;
using Content.Shared._BW.Economy;
using Content.Shared.CartridgeLoader;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Economy;

public sealed partial class BankUi : UIFragment
{
    private BankAccountControl? _control;

    public override Control GetUIFragmentRoot()
    {
        return _control!;
    }

    public override void Setup(BoundUserInterface userInterface, EntityUid? fragmentOwner)
    {
        _control = new BankAccountControl
        {
            CanWithdraw = false,
            Margin = new Thickness(12, 10),
        };
        _control.OnRequest += request =>
            userInterface.SendMessage(new CartridgeUiMessage(new BankCartridgeRequestEvent(request)));
    }

    public override void UpdateState(BoundUserInterfaceState state)
    {
    }
}
