using Content.Shared.CartridgeLoader;
using Robust.Shared.Serialization;

namespace Content.Shared._BW.Economy;

[Serializable, NetSerializable]
public enum BankOperation : byte
{
    Deposit,
    Withdraw,
    Transfer,
}

[Serializable, NetSerializable]
public readonly record struct BankRequest(BankOperation Operation, int Amount, int TargetAccount = 0);

[Serializable, NetSerializable]
public readonly record struct BankAccountInfo(int Number, int Balance, int Advance, int Salary, bool War);

[Serializable, NetSerializable]
public sealed class BankAtmRequestMessage(BankRequest request) : BoundUserInterfaceMessage
{
    public readonly BankRequest Request = request;
}

[Serializable, NetSerializable]
public sealed class BankCartridgeRequestEvent(BankRequest request) : CartridgeMessageEvent
{
    public readonly BankRequest Request = request;
}

[Serializable, NetSerializable]
public sealed class BankAccountInfoEvent(BankAccountInfo? account) : EntityEventArgs
{
    public readonly BankAccountInfo? Account = account;
}

[Serializable, NetSerializable]
public sealed class BankCharacterBalancesEvent(Dictionary<int, int> balances) : EntityEventArgs
{
    public readonly Dictionary<int, int> Balances = balances;
}
