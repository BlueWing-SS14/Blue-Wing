namespace Content.Server._BW.NanoParty;

[ByRefEvent]
public readonly record struct NanoPartyTestBuiltEvent(IReadOnlyList<EntityUid> Contestants);

[ByRefEvent]
public readonly record struct NanoPartyTestStartedEvent;

[ByRefEvent]
public readonly record struct NanoPartyTestEndedEvent;

[ByRefEvent]
public readonly record struct NanoPartyContestantOutEvent(EntityUid Body);
