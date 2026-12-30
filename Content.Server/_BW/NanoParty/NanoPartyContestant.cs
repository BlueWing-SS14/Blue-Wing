using Content.Shared._BW.NanoParty;
using Content.Shared.Preferences;
using Robust.Shared.Map;
using Robust.Shared.Network;

namespace Content.Server._BW.NanoParty;

public sealed class NanoPartyContestant(int number, NetUserId user, string name)
{
    public int Number = number;
    public readonly NetUserId User = user;
    public string Name = name;
    public HumanoidCharacterProfile? Profile;
    public EntityUid Mind;
    public EntityUid? Original;
    public EntityCoordinates? ReturnTo;
    public (EntityUid Owner, string Id)? Container;
    public EntityUid? Body;
    public EntityUid? Spectator;
    public EntityUid? Camera;
    public TimeSpan? SpectatorMovesAt;
    public int Score;
    public NanoPartyContestantStatus Status = NanoPartyContestantStatus.Waiting;

    public bool Playing => Status == NanoPartyContestantStatus.Playing;
}
