// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Communications;
using Content.Server.StationEvents.Components;
using Content.Server.StationEvents.Events;
using Content.Shared.Station.Components;
using Content.Shared.Database;
using Content.Shared.Dataset;
using Content.Shared.GameTicking.Components;
using Content.Shared.Random.Helpers;

namespace Content.Trauma.Server.Degradation;

public sealed partial class AnnouncementFailureRule : StationEventSystem<AnnouncementFailureRuleComponent>
{
    [Dependency] private DistortionSystem _distortion = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    private static readonly ProtoId<LocalizedDatasetPrototype> Messages = "DegradationAnnouncements";
    private const float Distortion = 0.33f;

    protected override void Started(Entity<AnnouncementFailureRuleComponent, GameRuleComponent> ent, ref GameRuleStartedEvent args)
    {
        base.Started(ent, ref args);

        if (!Station.TryGetRandomStation<StationEventEligibleComponent>(out var station))
            return;

        var message = RobustRandom.Pick(_proto.Index(Messages));
        ChatSystem.DispatchStationAnnouncement(station.Value,
            _distortion.Distort(message, Distortion),
            Loc.GetString("degradation-announcement-sender"),
            colorOverride: Color.DarkGray);

        EnsureComp<CorruptedAnnouncementsComponent>(station.Value).Remaining = ent.Comp1.Corrupted;
    }

    [SubscribeLocalEvent]
    private void OnAnnouncement(ref CommunicationConsoleAnnouncementEvent args)
    {
        if (Station.GetOwningStation(args.Uid) is not { } station || !TryComp<CorruptedAnnouncementsComponent>(station, out var comp))
            return;

        AdminLogManager.Add(LogType.Chat, LogImpact.Low, $"Interference replaced an announcement by {ToPrettyString(args.Sender):player}: {args.Text}");
        args.Text = _distortion.Distort(Loc.GetString("degradation-announcement-failed"), Distortion);

        if (--comp.Remaining <= 0)
            RemComp(station, comp);
    }
}
