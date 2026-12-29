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
    public TimeSpan InactiveTime;

    [ViewVariables]
    public TimeSpan? InactiveSince;

    // Discard stale asynchronous reads when another operation updates the balance.
    public int Revision;
    public bool RefreshAfterOperation;

    [ViewVariables]
    public bool Busy;

    [ViewVariables]
    public TimeSpan NextRequest;

    [ViewVariables]
    public TimeSpan NextRefresh;
}
