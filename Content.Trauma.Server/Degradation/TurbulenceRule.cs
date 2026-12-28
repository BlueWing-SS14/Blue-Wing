// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.StationEvents.Events;
using Content.Shared.Buckle.Components;
using Content.Shared.Camera;
using Content.Shared.GameTicking.Components;
using Content.Shared.Station.Components;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Robust.Shared.Random;

namespace Content.Trauma.Server.Degradation;

public sealed partial class TurbulenceRule : StationEventSystem<TurbulenceRuleComponent>
{
    [Dependency] private SharedCameraRecoilSystem _recoil = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private ThrowingSystem _throwing = default!;

    /// <summary>
    /// The station is picked before the delay, only its people are warned.
    /// </summary>
    protected override void Added(Entity<TurbulenceRuleComponent, GameRuleComponent> ent, ref GameRuleAddedEvent args)
    {
        base.Added(ent, ref args);

        if (!Station.TryGetRandomStation<StationEventEligibleComponent>(out var station))
            return;

        ent.Comp1.Station = station.Value;
        ChatSystem.DispatchStationAnnouncement(station.Value, Loc.GetString(ent.Comp1.Announcement), announcementSound: ent.Comp1.Sound);
    }

    protected override void Started(Entity<TurbulenceRuleComponent, GameRuleComponent> ent, ref GameRuleStartedEvent args)
    {
        base.Started(ent, ref args);

        var comp = ent.Comp1;
        if (comp.Station == null)
            return;

        comp.JerksLeft = comp.Jerks.Next(RobustRandom);
        comp.NextJerk = Timing.CurTime + RobustRandom.Next(comp.MinDelay, comp.MaxDelay);
    }

    protected override void ActiveTick(EntityUid uid, TurbulenceRuleComponent component, GameRuleComponent gameRule, float frameTime)
    {
        base.ActiveTick(uid, component, gameRule, frameTime);

        if (component.JerksLeft <= 0 || Timing.CurTime < component.NextJerk)
            return;

        component.JerksLeft--;
        component.NextJerk = Timing.CurTime + RobustRandom.Next(component.MinDelay, component.MaxDelay);
        if (component.Station is { } station && !TerminatingOrDeleted(station) && Station.GetLargestGrid(station) is { } grid)
            Jerk(grid, component);
    }

    private void Jerk(EntityUid grid, TurbulenceRuleComponent comp)
    {
        var direction = RobustRandom.NextAngle().ToVec();

        // stunned people drop their items on the grid, so its children can't be enumerated while doing that
        var victims = new List<Entity<BuckleComponent>>();
        var query = EntityQueryEnumerator<BuckleComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var buckle, out var xform))
        {
            if (xform.GridUid == grid)
                victims.Add((uid, buckle));
        }

        foreach (var (uid, buckle) in victims)
        {
            _recoil.KickCamera(uid, direction);

            // anyone inside of a locker or a mech is only shaken
            if (buckle.Buckled || Transform(uid).ParentUid != grid)
                continue;

            _stun.TryUpdateParalyzeDuration(uid, comp.StunTime);
            _throwing.TryThrow(uid, direction * comp.ThrowDistance, comp.ThrowSpeed, predicted: false);
        }
    }
}
