using Content.Shared.Chemistry;
using Content.Shared.Chemistry.Components;
using Content.Shared.FixedPoint;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client.Chemistry.UI;

[UsedImplicitly]
public sealed class TransferAmountBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [ViewVariables]
    private TransferAmountWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<TransferAmountWindow>();

        if (EntMan.TryGetComponent<SolutionTransferComponent>(Owner, out var comp))
        {
            _window.SetBounds(comp.MinimumTransferAmount.Int(), comp.MaximumTransferAmount.Int());
            _window.AmountDrum.Value = comp.TransferAmount.Float(); // BW
        } // BW

        _window.ApplyButton.OnPressed += _ =>
        {
            // BW start
            SendPredictedMessage(new TransferAmountSetValueMessage(FixedPoint2.New((int) _window.AmountDrum.Value)));
            _window.Close();
            // BW end
        };
    }
}
