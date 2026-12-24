// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.StationEvents.Components;
using Content.Server.StationEvents.Events;
using Content.Shared.Station.Components;
using Content.Shared.GameTicking.Components;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Robust.Shared.Random;

namespace Content.Trauma.Server.Degradation;

public sealed partial class LightFailureRule : StationEventSystem<LightFailureRuleComponent>
{
    [Dependency] private SharedPoweredLightSystem _light = default!;

    protected override void Started(Entity<LightFailureRuleComponent, GameRuleComponent> ent, ref GameRuleStartedEvent args)
    {
        base.Started(ent, ref args);

        if (!Station.TryGetRandomStation<StationEventEligibleComponent>(out var station))
            return;

        var lights = new List<Entity<PoweredLightComponent>>();
        var query = EntityQueryEnumerator<PoweredLightComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var light, out var xform))
        {
            // bulbs are mostly in small rooms and maintenance where nobody would notice
            if (light.CurrentLit && light.BulbType != LightBulbType.Bulb && Station.GetOwningStation(uid, xform) == station.Value.Owner)
                lights.Add((uid, light));
        }

        RobustRandom.Shuffle(lights);
        var count = Math.Min(ent.Comp1.Count.Next(RobustRandom), lights.Count);
        for (var i = 0; i < count; i++)
        {
            _light.TryDestroyBulb(lights[i], lights[i].Comp);
        }
    }
}
