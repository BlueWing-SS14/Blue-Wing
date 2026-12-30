using Robust.Shared.GameStates;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._BW.NanoParty;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class NanoPartyTelevisionComponent : Component
{
    public const int MaxVolume = 10;

    [DataField, AutoNetworkedField]
    public bool On = true;

    [DataField, AutoNetworkedField]
    public int Channel;

    [DataField, AutoNetworkedField]
    public int Volume = 6;

    [DataField]
    public bool TurnsOnForShow = true;

    [DataField]
    public SpriteSpecifier? Picture;
}

[Serializable, NetSerializable]
public enum NanoPartyTelevisionUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum NanoPartyTelevisionVisuals : byte
{
    OnAir,
}

[Serializable, NetSerializable]
public sealed class NanoPartyTelevisionPowerMessage(bool on) : BoundUserInterfaceMessage
{
    public readonly bool On = on;
}

[Serializable, NetSerializable]
public sealed class NanoPartyTelevisionChannelMessage(int channel) : BoundUserInterfaceMessage
{
    public readonly int Channel = channel;
}

[Serializable, NetSerializable]
public sealed class NanoPartyTelevisionVolumeMessage(int volume) : BoundUserInterfaceMessage
{
    public readonly int Volume = volume;
}
