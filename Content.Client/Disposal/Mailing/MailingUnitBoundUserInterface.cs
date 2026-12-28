using Content.Client.Disposal.Unit;
using Content.Client.Power.EntitySystems;
using Content.Shared.Disposal.Components;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using System.Linq;

namespace Content.Client.Disposal.Mailing;

public sealed class MailingUnitBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private MailingUnitWindow? _mailingUnitWindow;

    public MailingUnitBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    private void ButtonPressed(DisposalUnitUiButton button)
    {
        SendPredictedMessage(new DisposalUnitUiButtonPressedMessage(button));
    }

    // BW: the window has cards and not a list
    private void TargetSelected(string target)
    {
        SendPredictedMessage(new TargetSelectedMessage(target));
    }

    protected override void Open()
    {
        base.Open();

        _mailingUnitWindow = this.CreateWindow<MailingUnitWindow>();
        _mailingUnitWindow.OpenCenteredRight();

        _mailingUnitWindow.Panel.Eject.OnPressed += _ => ButtonPressed(DisposalUnitUiButton.Eject);
        _mailingUnitWindow.Panel.Engage.OnPressed += _ => ButtonPressed(DisposalUnitUiButton.Engage);
        _mailingUnitWindow.Panel.Power.OnPressed += _ => ButtonPressed(DisposalUnitUiButton.Power);

        _mailingUnitWindow.OnTargetSelected += TargetSelected; // BW

        if (EntMan.TryGetComponent(Owner, out MailingUnitComponent? component))
        {
            Refresh((Owner, component));
        }
    }

    public override void Update()
    {
        base.Update();

        if (EntMan.TryGetComponent(Owner, out MailingUnitComponent? component))
        {
            Refresh((Owner, component));
        }
    }

    public void Refresh(Entity<MailingUnitComponent> entity)
    {
        if (_mailingUnitWindow == null)
            return;

        var name = EntMan.GetComponent<MetaDataComponent>(entity.Owner).EntityName;

        _mailingUnitWindow.Title = string.IsNullOrEmpty(entity.Comp.Tag)
            ? Loc.GetString("ui-mailing-unit-window-title", ("name", name))
            : Loc.GetString("ui-mailing-unit-window-title-tagged", ("tag", entity.Comp.Tag));
        _mailingUnitWindow.SetTargets(entity.Comp.TargetList, entity.Comp.Target); // BW

        if (!EntMan.TryGetComponent(entity.Owner, out DisposalUnitComponent? disposals))
            return;

        var disposalSystem = EntMan.System<DisposalUnitSystem>();
        var disposalState = disposalSystem.GetState((Owner, disposals));
        var fullPressure = disposalSystem.EstimatedFullPressure((Owner, disposals));
        var pressurePerSecond = disposals.PressurePerSecond;

        // BW
        _mailingUnitWindow.Panel.Populate(
            EntMan.System<PowerReceiverSystem>().IsPowered(Owner),
            disposals.Engaged,
            disposalState,
            fullPressure,
            pressurePerSecond);
    }
}
