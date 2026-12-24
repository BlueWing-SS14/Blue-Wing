// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.StationEvents.Components;
using Content.Server.StationEvents.Events;
using Content.Shared.Station.Components;
using Content.Shared.EntityTable;
using Content.Shared.GameTicking.Components;
using Content.Shared.Popups;
using Robust.Shared.Map;
using Robust.Shared.Random;

namespace Content.Trauma.Server.Degradation;

public sealed partial class VentSwarmRule : StationEventSystem<VentSwarmRuleComponent>
{
    [Dependency] private EntityTableSystem _entityTable = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    protected override void Started(Entity<VentSwarmRuleComponent, GameRuleComponent> ent, ref GameRuleStartedEvent args)
    {
        base.Started(ent, ref args);

        if (!Station.TryGetRandomStation<StationEventEligibleComponent>(out var station))
            return;

        var vents = new List<EntityCoordinates>();
        var query = EntityQueryEnumerator<VentCritterSpawnLocationComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (Station.GetOwningStation(uid, xform) == station.Value.Owner)
                vents.Add(xform.Coordinates);
        }

        if (vents.Count == 0)
            return;

        foreach (var id in _entityTable.GetSpawns(ent.Comp1.Table))
        {
            var time = Timing.CurTime + RobustRandom.NextDouble() * ent.Comp1.MaxDelay;
            ent.Comp1.Spawns.Add((time, id, RobustRandom.Pick(vents)));
        }
    }

    protected override void ActiveTick(EntityUid uid, VentSwarmRuleComponent component, GameRuleComponent gameRule, float frameTime)
    {
        base.ActiveTick(uid, component, gameRule, frameTime);

        for (var i = component.Spawns.Count - 1; i >= 0; i--)
        {
            var (time, id, coords) = component.Spawns[i];
            if (Timing.CurTime < time)
                continue;

            component.Spawns.RemoveAt(i);
            if (!coords.IsValid(EntityManager))
                continue;

            var spawned = SpawnAtPosition(id, coords);
            _popup.PopupEntity(Loc.GetString("degradation-vent-popup", ("spawned", spawned)), spawned);
        }
    }
}
