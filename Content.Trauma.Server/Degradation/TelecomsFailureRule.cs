// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Power.EntitySystems;
using Content.Server.StationEvents.Components;
using Content.Server.StationEvents.Events;
using Content.Shared.Station.Components;
using Content.Shared.Database;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.GameTicking.Components;
using Content.Shared.Radio.Components;
using Content.Shared.Verbs;
using Content.Trauma.Common.Effects;
using Content.Trauma.Common.Radio;
using Content.Trauma.Shared.Degradation;
using Robust.Shared.Random;

namespace Content.Trauma.Server.Degradation;

public sealed partial class TelecomsFailureRule : StationEventSystem<TelecomsFailureRuleComponent>
{
    [Dependency] private CommonSparksSystem _sparks = default!;
    [Dependency] private DistortionSystem _distortion = default!;
    [Dependency] private PowerReceiverSystem _power = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;

    protected override void Started(Entity<TelecomsFailureRuleComponent, GameRuleComponent> ent, ref GameRuleStartedEvent args)
    {
        base.Started(ent, ref args);

        if (!Station.TryGetRandomStation<StationEventEligibleComponent>(out var station))
            return;

        var servers = new List<EntityUid>();
        var query = EntityQueryEnumerator<TelecomServerComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (Station.GetOwningStation(uid, xform) == station.Value.Owner)
                servers.Add(uid);
        }

        if (servers.Count == 0)
            return;

        var server = RobustRandom.Pick(servers);
        EnsureComp<FaultyTelecomServerComponent>(server);
        _sparks.DoSparks(server);
    }

    [SubscribeLocalEvent]
    private void OnDistortMessage(ref DistortRadioMessageEvent args)
    {
        var query = EntityQueryEnumerator<FaultyTelecomServerComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out var xform))
        {
            if (xform.MapID != args.Map || !_power.IsPowered(uid))
                continue;

            args.Message = _distortion.Distort(args.Message, comp.Distortion);
            return;
        }
    }

    [SubscribeLocalEvent]
    private void OnExamined(Entity<FaultyTelecomServerComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("degradation-telecoms-examine"));
    }

    [SubscribeLocalEvent]
    private void OnGetVerbs(Entity<FaultyTelecomServerComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !args.CanComplexInteract)
            return;

        var user = args.User;
        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString("degradation-telecoms-repair"),
            Act = () => _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, user, ent.Comp.RepairDelay, new RepairTelecomServerDoAfterEvent(), ent, ent)
            {
                BreakOnMove = true,
                BreakOnDamage = true,
                NeedHand = true,
            }),
        });
    }

    [SubscribeLocalEvent]
    private void OnRepaired(Entity<FaultyTelecomServerComponent> ent, ref RepairTelecomServerDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;
        _sparks.DoSparks(ent);
        AdminLogManager.Add(LogType.Action, LogImpact.Low, $"{ToPrettyString(args.User):player} repaired {ToPrettyString(ent)}");
        RemCompDeferred(ent, ent.Comp);
    }
}
