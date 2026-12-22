// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared.GhostCosmetics;

/// <summary>
/// Cosmetics shown on a patron's ghost.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class GhostCosmeticsComponent : Component
{
    [DataField, AutoNetworkedField]
    public ProtoId<GhostCosmeticPrototype>? Particles;

    [DataField, AutoNetworkedField]
    public ProtoId<GhostCosmeticPrototype>? Hat;

    [DataField, AutoNetworkedField]
    public ProtoId<GhostCosmeticPrototype>? Mask;
}

/// <summary>
/// Sent by the client to save its ghost cosmetics.
/// </summary>
[Serializable, NetSerializable]
public sealed class ChangeGhostCosmeticsEvent : EntityEventArgs
{
    public ProtoId<GhostCosmeticPrototype>? Particles;
    public ProtoId<GhostCosmeticPrototype>? Hat;
    public ProtoId<GhostCosmeticPrototype>? Mask;
}
