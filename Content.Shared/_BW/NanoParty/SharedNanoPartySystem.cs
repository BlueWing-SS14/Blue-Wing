using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Shared.Ghost.Components;
using Content.Shared.Interaction;
using Content.Shared.Power.EntitySystems;
using Content.Shared.UserInterface;
using Content.Shared.Verbs;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._BW.NanoParty;

public abstract partial class SharedNanoPartySystem : EntitySystem
{
    [Dependency] protected IPrototypeManager Prototypes = default!;
    [Dependency] protected SharedPowerReceiverSystem Power = default!;
    [Dependency] protected SharedUserInterfaceSystem Ui = default!;

    public bool IsOnAir => TryGetShow(out var show) && show.Comp.Stage != NanoPartyStage.Off;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NanoPartyTelevisionComponent, ActivateInWorldEvent>(OnTelevisionActivate, before: [typeof(ActivatableUISystem)]);
        SubscribeLocalEvent<NanoPartyTelevisionComponent, GetVerbsEvent<AlternativeVerb>>(OnTelevisionVerbs);
    }

    private void OnTelevisionActivate(Entity<NanoPartyTelevisionComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex || !IsOnAir || !Power.IsPowered(ent.Owner))
            return;

        args.Handled = TryWatch(ent, args.User);
    }

    private void OnTelevisionVerbs(Entity<NanoPartyTelevisionComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract && !HasComp<GhostComponent>(args.User) || !Power.IsPowered(ent.Owner))
            return;

        var user = args.User;
        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString("nanoparty-television-verb"),
            Icon = new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/VerbIcons/vv.svg.192dpi.png")),
            Act = () => TryWatch(ent, user),
        });
    }

    private bool TryWatch(Entity<NanoPartyTelevisionComponent> ent, EntityUid user)
    {
        var attempt = new UserOpenActivatableUIAttemptEvent(user, ent, false);
        RaiseLocalEvent(user, attempt);
        return !attempt.Cancelled && Ui.TryToggleUi(ent.Owner, NanoPartyTelevisionUiKey.Key, user);
    }

    public bool TryGetShow(out Entity<NanoPartyShowComponent> show)
    {
        var query = EntityQueryEnumerator<NanoPartyShowComponent>();
        if (query.MoveNext(out var uid, out var comp))
        {
            show = (uid, comp);
            return true;
        }

        show = default;
        return false;
    }

    public bool TryGetTest(EntProtoId? id, [NotNullWhen(true)] out NanoPartyTestComponent? test)
    {
        test = null;
        return id is { } known
               && Prototypes.TryIndex(known, out var prototype)
               && prototype.TryComp(out test, Factory);
    }

    public List<(EntProtoId Id, NanoPartyTestComponent Test)> GetTests()
    {
        var tests = new List<(EntProtoId Id, NanoPartyTestComponent Test)>();
        foreach (var prototype in Prototypes.EnumeratePrototypes<EntityPrototype>())
        {
            if (!prototype.Abstract && prototype.TryComp<NanoPartyTestComponent>(out var test, Factory))
                tests.Add((prototype.ID, test));
        }

        return tests.OrderBy(entry => entry.Test.Order).ThenBy(entry => entry.Id.Id).ToList();
    }

    public static NetEntity? GetChannelCamera(NanoPartyShowComponent show, int channel)
    {
        if (channel > 0 && channel <= show.Contestants.Count && show.Contestants[channel - 1].Camera is { } camera)
            return camera;

        return show.Camera;
    }
}
