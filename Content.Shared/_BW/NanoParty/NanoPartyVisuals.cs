using Robust.Shared.Serialization;

namespace Content.Shared._BW.NanoParty;

[Serializable, NetSerializable]
public enum NanoPartyVisuals : byte
{
    Plate,
    Lamp,
    Saw,
    Device,
    BenchFrame,
    BenchBarrel,
    BenchBolt,
}

[Serializable, NetSerializable]
public enum NanoPartyPlateState : byte
{
    Blank,
    Cross,
    Square,
    Circle,
    Down,
}

[Serializable, NetSerializable]
public enum NanoPartyLampState : byte
{
    Off,
    Free,
    Taken,
}
