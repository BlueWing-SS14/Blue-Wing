using Robust.Shared.Audio;
using Robust.Shared.Serialization;

namespace Content.Shared._BW.Economy;

[RegisterComponent]
public sealed partial class BankAtmComponent : Component
{
    [DataField]
    public SoundSpecifier DepositSound = new SoundPathSpecifier("/Audio/Machines/scanning.ogg");

    [DataField]
    public SoundSpecifier WithdrawSound = new SoundPathSpecifier("/Audio/Machines/tray_eject.ogg");
}

[Serializable, NetSerializable]
public enum BankAtmUiKey : byte
{
    Key,
}
