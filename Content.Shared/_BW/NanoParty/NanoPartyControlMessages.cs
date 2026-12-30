using Content.Shared.Eui;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._BW.NanoParty;

[Serializable, NetSerializable]
public enum NanoPartyCandidateStatus : byte
{
    Ready,
    Observer,
    Lobby,
    Gulag,
    OnAir,
}

[Serializable, NetSerializable]
public readonly record struct NanoPartyCandidate(
    NetUserId User,
    string Login,
    string Character,
    NanoPartyCandidateStatus Status)
{
    public bool Eligible => Status is NanoPartyCandidateStatus.Ready or NanoPartyCandidateStatus.Observer;
}

[Serializable, NetSerializable]
public readonly record struct NanoPartyConditions(bool Announce, bool Shuffle, bool LosersStay);

[Serializable, NetSerializable]
public sealed class NanoPartyControlState(List<NanoPartyCandidate> candidates, NetUserId? chosen) : EuiStateBase
{
    public readonly List<NanoPartyCandidate> Candidates = candidates;
    public readonly NetUserId? Chosen = chosen;
}

[Serializable, NetSerializable]
public sealed class NanoPartyControlRefreshMessage : EuiMessageBase;

[Serializable, NetSerializable]
public sealed class NanoPartyControlStopMessage : EuiMessageBase;

[Serializable, NetSerializable]
public sealed class NanoPartyControlStartMessage(
    List<NetUserId> users,
    List<EntProtoId> tests,
    NanoPartyConditions conditions) : EuiMessageBase
{
    public readonly List<NetUserId> Users = users;
    public readonly List<EntProtoId> Tests = tests;
    public readonly NanoPartyConditions Conditions = conditions;
}

[Serializable, NetSerializable]
public sealed class NanoPartyControlReplyMessage(string text, bool failed) : EuiMessageBase
{
    public readonly string Text = text;
    public readonly bool Failed = failed;
}
