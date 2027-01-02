// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Actions;
using Content.Shared.Body.Systems;
using Content.Shared.Charges.Systems;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Hands;
using Content.Shared.IdentityManagement;
using Content.Shared.Medical;
using Content.Shared.Mobs.Systems;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Nutrition.Prototypes;
using Content.Shared.Popups;
using Content.Shared.Random.Helpers;
using Content.Shared.Throwing;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

namespace Content.Trauma.Shared._BW.Felinid;

public sealed partial class FelinidHairballSystem : EntitySystem
{
    private static readonly SatiationValue Overfed = "Overfed";

    [Dependency] private BloodstreamSystem _bloodstream = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private IngestionSystem _ingestion = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SatiationSystem _satiation = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedChargesSystem _charges = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedSolutionContainerSystem _solution = default!;
    [Dependency] private VomitSystem _vomit = default!;
    [Dependency] private EntityQuery<EdibleComponent> _edibleQuery = default!;
    [Dependency] private EntityQuery<FelinidHairballComponent> _felinidQuery = default!;
    [Dependency] private EntityQuery<SatiationComponent> _satiationQuery = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient)
            return;

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<CoughingUpHairballComponent, FelinidHairballComponent>();
        while (query.MoveNext(out var uid, out var coughing, out var comp))
        {
            if (now < coughing.EndTime)
                continue;

            RemCompDeferred(uid, coughing);
            if (!_mobState.IsDead(uid))
                SpawnHairball((uid, comp));
        }
    }

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<FelinidHairballComponent> ent, ref MapInitEvent args)
    {
        _actions.AddAction(ent.Owner, ref ent.Comp.ActionEntity, ent.Comp.Action);
        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<FelinidHairballComponent> ent, ref ComponentShutdown args)
    {
        _actions.RemoveAction(ent.Owner, ent.Comp.ActionEntity);
    }

    [SubscribeLocalEvent]
    private void OnHairball(Entity<FelinidHairballComponent> ent, ref FelinidHairballActionEvent args)
    {
        if (args.Handled || !_ingestion.HasMouthAvailable(ent))
            return;

        args.Handled = true;

        var message = Loc.GetString("felinid-hairball-cough", ("name", Identity.Entity(ent, EntityManager)));
        _popup.PopupPredicted(message, ent, ent);
        _audio.PlayPredicted(ent.Comp.CoughSound, ent, ent);

        if (_net.IsServer)
            EnsureComp<CoughingUpHairballComponent>(ent).EndTime = _timing.CurTime + ent.Comp.CoughTime;
    }

    [SubscribeLocalEvent]
    private void OnGetFoodActions(Entity<FelinidFoodComponent> ent, ref GetItemActionsEvent args)
    {
        // Edible is taken away from mice that must not be eaten, like blob carriers
        if (args.InHands && _felinidQuery.HasComp(args.User) && _edibleQuery.HasComp(ent))
            args.AddAction(ref ent.Comp.ActionEntity, ent.Comp.Action);
    }

    [SubscribeLocalEvent]
    private void OnEat(Entity<FelinidFoodComponent> ent, ref FelinidEatMouseActionEvent args)
    {
        var user = args.Performer;
        if (args.Handled ||
            !_edibleQuery.HasComp(ent) ||
            !_felinidQuery.TryComp(user, out var felinid) ||
            !_satiationQuery.TryComp(user, out var satiation))
            return;

        if (_satiation.IsValueInRange((user, satiation), SatiationSystem.Hunger, above: Overfed))
        {
            _popup.PopupClient(Loc.GetString("food-system-you-cannot-eat-any-more"), user, user, PopupType.SmallCaution);
            return;
        }

        if (!_ingestion.HasMouthAvailable(user))
            return;

        args.Handled = true;

        if (felinid.ActionEntity is { } action)
            _charges.SetCharges(action, 1);

        _satiation.ModifyValue((user, satiation), SatiationSystem.Hunger, ent.Comp.Hunger);
        _audio.PlayPredicted(felinid.EatSound, user, user);
        PredictedQueueDel(ent.Owner);
    }

    [SubscribeLocalEvent]
    private void OnHairballHit(Entity<HairballComponent> ent, ref ThrowDoHitEvent args)
    {
        TryMakeSick(ent, args.Target);
    }

    [SubscribeLocalEvent]
    private void OnHairballPickup(Entity<HairballComponent> ent, ref BeforeGettingEquippedHandEvent args)
    {
        if (!args.Cancelled && TryMakeSick(ent, args.User))
            args.Cancelled = true;
    }

    private bool TryMakeSick(Entity<HairballComponent> ent, EntityUid target)
    {
        if (_felinidQuery.HasComp(target) ||
            !_satiationQuery.HasComp(target) ||
            _mobState.IsDead(target) ||
            !SharedRandomExtensions.PredictedProb(_timing, ent.Comp.VomitChance, GetNetEntity(ent), GetNetEntity(target)))
            return false;

        _vomit.Vomit(target);
        return true;
    }

    private void SpawnHairball(Entity<FelinidHairballComponent> ent)
    {
        var hairball = SpawnAtPosition(ent.Comp.Hairball, Transform(ent).Coordinates);
        if (!TryComp<HairballComponent>(hairball, out var comp) ||
            !_solution.TryGetSolution(hairball, comp.Solution, out var solution, out _) ||
            _bloodstream.FlushChemicals(ent.Owner, ent.Comp.PurgeAmount) is not { } chemicals)
            return;

        _solution.TryAddSolution(solution.Value, chemicals);
    }
}
