// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Power.EntitySystems;
using Content.Server.StationEvents.Components;
using Content.Server.StationEvents.Events;
using Content.Shared.Station.Components;
using Content.Shared.GameTicking.Components;
using Content.Shared.Gravity;
using Robust.Shared.Random;

namespace Content.Trauma.Server.Degradation;

public sealed partial class GravityFailureRule : StationEventSystem<GravityFailureRuleComponent>
{
    [Dependency] private DistortionSystem _distortion = default!;
    [Dependency] private PowerChargeSystem _charge = default!;

    private const float Distortion = 0.15f;

    protected override void Started(Entity<GravityFailureRuleComponent, GameRuleComponent> ent, ref GameRuleStartedEvent args)
    {
        base.Started(ent, ref args);

        if (!Station.TryGetRandomStation<StationEventEligibleComponent>(out var station))
            return;

        var generators = new List<EntityUid>();
        var query = EntityQueryEnumerator<GravityGeneratorComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var generator, out var xform))
        {
            if (generator.GravityActive && Station.GetOwningStation(uid, xform) == station.Value.Owner)
                generators.Add(uid);
        }

        if (generators.Count == 0)
            return;

        ChatSystem.DispatchStationAnnouncement(station.Value,
            _distortion.Distort(Loc.GetString("degradation-gravity-announcement"), Distortion),
            Loc.GetString("degradation-gravity-sender"),
            colorOverride: Color.DarkGray);
        _charge.Discharge(RobustRandom.Pick(generators));
    }
}
