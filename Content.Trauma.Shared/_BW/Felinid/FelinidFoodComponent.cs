// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared._BW.Felinid;

/// <summary>
/// Something small that a mob with <see cref="FelinidHairballComponent"/> can eat whole while holding it.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class FelinidFoodComponent : Component
{
    [DataField]
    public EntProtoId Action = "ActionFelinidEatMouse";

    [DataField, AutoNetworkedField]
    public EntityUid? ActionEntity;

    [DataField]
    public float Hunger = 50f;
}
