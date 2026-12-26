namespace Content.Shared._BW.SSDIndicator;

[ByRefEvent]
public readonly record struct SSDStripAttemptedEvent(EntityUid User, TimeSpan Duration);
