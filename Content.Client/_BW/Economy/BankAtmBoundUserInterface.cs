using Content.Shared._BW.Economy;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Economy;

[UsedImplicitly]
public sealed class BankAtmBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    protected override void Open()
    {
        base.Open();

        var window = this.CreateWindow<BankAtmWindow>();
        window.SetMachine(Owner);
        window.OnRequest += request => SendMessage(new BankAtmRequestMessage(request));
    }
}
