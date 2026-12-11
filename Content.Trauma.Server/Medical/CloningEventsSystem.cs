// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Cloning;
using Content.Server.Cloning.Components;
using Content.Server.Medical.Components;
using Content.Shared.DeviceLinking.Events;
using Content.Trauma.Common.Medical;
using Robust.Shared.Containers;

using Content.Shared.DeviceLinking;
using Content.Trauma.Shared.Genetics.Console;

namespace Content.Trauma.Server.Medical;

/// <summary>
/// Connect cloning console to events.
/// Also handles scanner port connected event for completion
/// </summary>
public sealed partial class CloningEventsSystem : EntitySystem
{
    [Dependency] private CloningConsoleSystem _cloningConsole = default!;
    [Dependency] private SharedDeviceLinkSystem _deviceLinks = default!; // BW: device links for scanner reassignment

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MedicalScannerComponent, MapInitEvent>(OnMapInit); // BW: restore scanner links on map init
        SubscribeLocalEvent<MedicalScannerComponent, NewLinkEvent>(OnNewLink);
        SubscribeLocalEvent<MedicalScannerComponent, EntInsertedIntoContainerMessage>(OnSubjectInserted);
        SubscribeLocalEvent<MedicalScannerComponent, EntRemovedFromContainerMessage>(OnSubjectRemoved);

        SubscribeLocalEvent<CloningConsoleComponent, ScannerConnectedEvent>(OnScannerConnected);
        SubscribeLocalEvent<CloningConsoleComponent, ScannerDisconnectedEvent>(OnScannerDisconnected);
    }

    private void OnNewLink(Entity<MedicalScannerComponent> ent, ref NewLinkEvent args)
    {
        if (args.Sink != ent.Owner || args.SinkPort != MedicalScannerComponent.ScannerPort || args.SourcePort != CloningConsoleComponent.ScannerPort)
            return;

        // BW start: only the selected scanner may restore the console, keep the physical links
        var anchored = Transform(ent).Anchored;
        foreach (var scanner in _deviceLinks.GetLinkedSinks(args.Source, CloningConsoleComponent.ScannerPort))
        {
            if (scanner == ent.Owner ||
                !TryComp<MedicalScannerComponent>(scanner, out var previous) ||
                previous.ConnectedConsole != args.Source)
                continue;

            previous.ConnectedConsole = null;
            if (!anchored)
            {
                var disconnect = new ScannerDisconnectedEvent(scanner);
                RaiseLocalEvent(args.Source, ref disconnect);
            }
        }

        ConnectScanner(ent, args.Source);
        // BW end
    }

    // BW start: restore scanner links on pre-initialized maps
    private void OnMapInit(Entity<MedicalScannerComponent> ent, ref MapInitEvent args)
    {
        RestoreConnectedConsole(ent);
    }

    private void RestoreConnectedConsole(Entity<MedicalScannerComponent> ent)
    {
        if (ent.Comp.ConnectedConsole != null || !TryComp<DeviceLinkSinkComponent>(ent, out var sink))
            return;

        foreach (var source in sink.LinkedSources)
        {
            if (!_deviceLinks.GetLinks(source, ent).Contains((CloningConsoleComponent.ScannerPort, MedicalScannerComponent.ScannerPort)))
                continue;

            if (HasOtherSelectedScanner(source, ent.Owner))
                continue;

            ConnectScanner(ent, source);
            break;
        }
    }

    private bool HasOtherSelectedScanner(EntityUid console, EntityUid scanner)
    {
        var activeScanner = CompOrNull<GeneticsScannerComponent>(console)?.Scanner
            ?? CompOrNull<CloningConsoleComponent>(console)?.GeneticScanner;
        if (activeScanner is { } active && active != scanner)
            return true;

        // Unanchoring clears the console's active scanner, not the scanner's selection.
        foreach (var linked in _deviceLinks.GetLinkedSinks(console, CloningConsoleComponent.ScannerPort))
        {
            if (linked != scanner && CompOrNull<MedicalScannerComponent>(linked)?.ConnectedConsole == console)
                return true;
        }

        return false;
    }
    // BW end

    private void ConnectScanner(Entity<MedicalScannerComponent> ent, EntityUid console) // BW: extracted from OnNewLink
    {
        // cloning console does this too but there's no harm
        // BW start: move the scanner away from its previous console
        if (ent.Comp.ConnectedConsole is { } oldConsole && oldConsole != console && !TerminatingOrDeleted(oldConsole))
        {
            var disconnect = new ScannerDisconnectedEvent(ent.Owner);
            RaiseLocalEvent(oldConsole, ref disconnect);
        }

        ent.Comp.ConnectedConsole = console;
        // BW end

        // BW start: an unanchored scanner cannot stay linked to the console
        if (!Transform(ent).Anchored)
        {
            var disconnect = new ScannerDisconnectedEvent(ent.Owner);
            RaiseLocalEvent(console, ref disconnect);
            return;
        }
        // BW end

        var ev = new ScannerConnectedEvent(ent.Owner);
        RaiseLocalEvent(console, ref ev); // BW: args.Source -> console

        // BW start: sync a subject already inside the scanner
        if (ent.Comp.BodyContainer.ContainedEntity is { } subject)
        {
            var inserted = new ScannerInsertedEvent(ent.Owner, subject);
            RaiseLocalEvent(console, ref inserted);
        }
        // BW end
    }

    private void OnSubjectInserted(Entity<MedicalScannerComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        // BW start: restore saved links and ignore unanchored insertions
        if (args.Container != ent.Comp.BodyContainer)
            return;

        RestoreConnectedConsole(ent);

        if (ent.Comp.ConnectedConsole is not {} console || !Transform(ent).Anchored)
            return;
        // BW end

        var ev = new ScannerInsertedEvent(ent, args.Entity);
        RaiseLocalEvent(console, ref ev);
    }

    private void OnSubjectRemoved(Entity<MedicalScannerComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        // BW start: restore saved links before checking ConnectedConsole
        if (args.Container != ent.Comp.BodyContainer)
            return;

        RestoreConnectedConsole(ent);

        if (ent.Comp.ConnectedConsole is not {} console)
            return;
        // BW end

        var ev = new ScannerEjectedEvent(ent, args.Entity);
        RaiseLocalEvent(console, ref ev);
    }

    private void OnScannerConnected(Entity<CloningConsoleComponent> ent, ref ScannerConnectedEvent args)
    {
        ent.Comp.GeneticScanner = args.Scanner; // BW: adopt the connecting scanner
        _cloningConsole.RecheckConnections(ent, ent.Comp.CloningPod, args.Scanner, ent);
    }

    private void OnScannerDisconnected(Entity<CloningConsoleComponent> ent, ref ScannerDisconnectedEvent args)
    {
        // BW start: only clear the scanner that is actually disconnecting
        if (ent.Comp.GeneticScanner != args.Scanner)
            return;

        ent.Comp.GeneticScanner = null;
        // BW end
        _cloningConsole.UpdateUserInterface(ent, ent);
    }
}
