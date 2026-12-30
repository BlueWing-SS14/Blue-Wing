using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._BW.NanoParty;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class NanoPartyShowComponent : Component
{
    [ViewVariables, AutoNetworkedField]
    public NanoPartyStage Stage;

    [ViewVariables, AutoNetworkedField]
    public TimeSpan StageStart;

    [ViewVariables, AutoNetworkedField]
    public TimeSpan StageEnd;

    [ViewVariables, AutoNetworkedField]
    public EntProtoId? Test;

    [ViewVariables, AutoNetworkedField]
    public int Round;

    [ViewVariables, AutoNetworkedField]
    public int Rounds;

    [ViewVariables, AutoNetworkedField]
    public NetEntity? Camera;

    [ViewVariables, AutoNetworkedField]
    public List<NanoPartyContestantInfo> Contestants = [];

    [ViewVariables, AutoNetworkedField]
    public string? Signal;

    [ViewVariables, AutoNetworkedField]
    public string? HostLine;

    [ViewVariables, AutoNetworkedField]
    public string? LastWinner;

    [DataField]
    public TimeSpan OpeningTime = TimeSpan.FromSeconds(10);

    [DataField]
    public TimeSpan BriefingTime = TimeSpan.FromSeconds(14);

    [DataField]
    public TimeSpan CountdownTime = TimeSpan.FromSeconds(3);

    [DataField]
    public TimeSpan AftermathTime = TimeSpan.FromSeconds(3);

    [DataField]
    public TimeSpan ResultsTime = TimeSpan.FromSeconds(9);

    [DataField]
    public TimeSpan FinaleTime = TimeSpan.FromSeconds(14);
}

[Serializable, NetSerializable]
public enum NanoPartyStage : byte
{
    Off,
    Opening,
    Briefing,
    Countdown,
    Playing,
    Results,
    Finale,
}

[Serializable, NetSerializable]
public enum NanoPartyContestantStatus : byte
{
    Waiting,
    Playing,
    Finished,
    Out,
}

[Serializable, NetSerializable]
public readonly record struct NanoPartyContestantInfo(
    int Number,
    NetUserId User,
    string Name,
    int Score,
    NanoPartyContestantStatus Status,
    NetEntity? Camera);
