using Content.Shared._BW.Economy;
using Content.Shared.CartridgeLoader;
using Content.Shared.Interaction;

namespace Content.Server._BW.Economy;

public sealed partial class BankSystem
{
    private void InitializeTerminals()
    {
        SubscribeLocalEvent<BankAtmComponent, BoundUIOpenedEvent>(OnAtmOpened);
        SubscribeLocalEvent<BankAtmComponent, BankAtmRequestMessage>(OnAtmRequest);
        SubscribeLocalEvent<BankAtmComponent, InteractUsingEvent>(OnAtmInteractUsing);

        SubscribeLocalEvent<BankCartridgeComponent, CartridgeUiReadyEvent>(OnCartridgeReady);
        SubscribeLocalEvent<BankCartridgeComponent, CartridgeMessageEvent>(OnCartridgeMessage);
        SubscribeLocalEvent<BankCartridgeComponent, CartridgeRelayedEvent<InteractUsingEvent>>(OnCartridgeInteractUsing);
    }

    private void OnAtmOpened(Entity<BankAtmComponent> ent, ref BoundUIOpenedEvent args)
    {
        if (args.UiKey is BankAtmUiKey.Key)
            OpenTerminal(args.Actor);
    }

    private void OnAtmRequest(Entity<BankAtmComponent> ent, ref BankAtmRequestMessage args)
    {
        if (!_power.IsPowered(ent))
            return;

        var request = args.Request;
        if (request.Operation == BankOperation.Withdraw)
            TryWithdraw(args.Actor, ent, request.Amount);
        else
            HandleRequest(args.Actor, ent, request);
    }

    private void OnAtmInteractUsing(Entity<BankAtmComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !IsCash(args.Used, out _) || !_power.IsPowered(ent))
            return;

        args.Handled = true;
        TryDeposit(args.User, ent, args.Used);
    }

    private void OnCartridgeReady(Entity<BankCartridgeComponent> ent, ref CartridgeUiReadyEvent args)
    {
        foreach (var actor in _ui.GetActors(args.Loader.Owner, args.Loader.Comp.UiKey))
        {
            OpenTerminal(actor);
        }
    }

    private void OnCartridgeMessage(Entity<BankCartridgeComponent> ent, ref CartridgeMessageEvent args)
    {
        if (args is BankCartridgeRequestEvent message)
            HandleRequest(args.Actor, GetEntity(args.LoaderUid), message.Request);
    }

    private void OnCartridgeInteractUsing(
        Entity<BankCartridgeComponent> ent,
        ref CartridgeRelayedEvent<InteractUsingEvent> args)
    {
        if (args.Args.Handled || !IsCash(args.Args.Used, out _))
            return;

        args.Args.Handled = true;
        TryDeposit(args.Args.User, args.Loader, args.Args.Used);
    }

    private void HandleRequest(EntityUid user, EntityUid terminal, BankRequest request)
    {
        switch (request.Operation)
        {
            case BankOperation.Deposit:
                TryDepositHeld(user, terminal, request.Amount);
                break;
            case BankOperation.Transfer:
                TryTransfer(user, request.TargetAccount, request.Amount);
                break;
        }
    }
}
