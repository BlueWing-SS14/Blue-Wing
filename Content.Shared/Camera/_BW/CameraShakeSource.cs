using Robust.Shared.Serialization;

namespace Content.Shared.Camera;

[Serializable, NetSerializable]
public enum CameraShakeSource : byte
{
    General = 0,

    Explosion = 1,
}
