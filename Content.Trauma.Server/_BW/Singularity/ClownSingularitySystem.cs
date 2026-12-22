using Content.Server.Administration.Logs;
using Content.Server.Singularity.EntitySystems;
using Content.Server.Singularity.Events;
using Content.Shared.Database;
using Content.Shared.Popups;
using Content.Shared.Singularity.Components;
using Content.Trauma.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;

namespace Content.Trauma.Server._BW.Singularity;

public sealed partial class ClownSingularitySystem : EntitySystem
{
    [Dependency] private IAdminLogManager _adminLogger = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _xform = default!;

    private static readonly EntProtoId ToySingularityPrototype = "SingularityToy";
    private static readonly SoundSpecifier HonkSound = new SoundPathSpecifier(
        "/Audio/Items/bikehorn.ogg",
        AudioParams.Default.WithVolume(4f));

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ClownComponent, EventHorizonConsumedEntityEvent>(OnClownConsumed, after: [typeof(EventHorizonSystem)]);
    }

    private void OnClownConsumed(Entity<ClownComponent> ent, ref EventHorizonConsumedEntityEvent args)
    {
        var singuloUid = args.EventHorizonUid;
        if (TerminatingOrDeleted(singuloUid) || EntityManager.IsQueuedForDeletion(singuloUid))
            return;

        if (args.EventHorizon.BeingConsumedByAnotherEventHorizon)
            return;

        if (!HasComp<SingularityComponent>(singuloUid))
            return;

        var xform = Transform(singuloUid);
        var coords = xform.Coordinates;
        EntityUid toy;
        if (_container.IsEntityInContainer(singuloUid))
        {
            toy = Spawn(ToySingularityPrototype, _xform.GetMapCoordinates(singuloUid, xform));
            _xform.AttachToGridOrMap(toy);
            coords = Transform(toy).Coordinates;
        }
        else
        {
            toy = Spawn(ToySingularityPrototype, coords);
        }

        if (!TerminatingOrDeleted(coords.EntityId))
        {
            _audio.PlayPvs(HonkSound, coords);
            _popup.PopupCoordinates(Loc.GetString("clown-singularity-transformed"), coords, PopupType.LargeCaution);
        }
        _adminLogger.Add(
            LogType.Action,
            LogImpact.High,
            $"{ToPrettyString(singuloUid):entity} consumed clown {ToPrettyString(ent):player} and transformed into {ToPrettyString(toy):entity}");

        QueueDel(singuloUid);
    }
}
