// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.StationEvents.Events;
using Content.Shared.Database;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.GameTicking.Components;
using Content.Shared.Humanoid;
using Content.Trauma.Common.Doors;
using Content.Trauma.Common.Effects;
using Robust.Shared.Player;
using Robust.Shared.Random;

namespace Content.Trauma.Server.Degradation;

public sealed partial class AirlockFailureRule : StationEventSystem<AirlockFailureRuleComponent>
{
    [Dependency] private CommonSparksSystem _sparks = default!;
    [Dependency] private SharedDoorSystem _door = default!;

    protected override void Started(Entity<AirlockFailureRuleComponent, GameRuleComponent> ent, ref GameRuleStartedEvent args)
    {
        base.Started(ent, ref args);

        var crew = new List<EntityUid>();
        var query = EntityQueryEnumerator<ActorComponent, HumanoidProfileComponent>();
        while (query.MoveNext(out var uid, out _, out _))
        {
            crew.Add(uid);
        }

        if (crew.Count == 0)
            return;

        // the same person can be picked multiple times
        for (var i = ent.Comp1.Count.Next(RobustRandom); i > 0; i--)
        {
            EnsureComp<AirlockFailerComponent>(RobustRandom.Pick(crew)).Charges++;
        }
    }

    [SubscribeLocalEvent]
    private void OnDoorOpened(Entity<DoorBoltComponent> ent, ref DoorOpenedEvent args)
    {
        if (args.User is not { } user ||
            !TryComp<AirlockFailerComponent>(user, out var failer) ||
            !RobustRandom.Prob(failer.Chance) ||
            !_door.TrySetBoltDown(ent, true))
            return;

        _sparks.DoSparks(ent);
        AdminLogManager.Add(LogType.EventStarted, LogImpact.Low, $"{ToPrettyString(ent)} jammed open from wear when {ToPrettyString(user):player} used it");

        if (--failer.Charges <= 0)
            RemCompDeferred(user, failer);
    }
}
