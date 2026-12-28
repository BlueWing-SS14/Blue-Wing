using Robust.Shared.Network;

namespace Content.Server._BW.Economy;

[RegisterComponent, Access(typeof(BankSystem))]
public sealed partial class BankAccountComponent : Component
{
    [ViewVariables]
    public NetUserId UserId;

    [ViewVariables]
    public int CharacterSlot;

    [ViewVariables]
    public int? AccountId;

    [ViewVariables]
    public int Balance;

    [ViewVariables]
    public TimeSpan JoinedAt;

    [ViewVariables]
    public bool Busy;

    [ViewVariables]
    public TimeSpan NextRequest;

    [ViewVariables]
    public TimeSpan NextRefresh;
}
