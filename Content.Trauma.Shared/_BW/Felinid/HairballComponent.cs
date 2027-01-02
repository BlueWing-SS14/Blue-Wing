// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared._BW.Felinid;

/// <summary>
/// Makes anyone without <see cref="FelinidHairballComponent"/> sick when they pick this up or get hit by it.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class HairballComponent : Component
{
    [DataField]
    public string Solution = "hairball";

    [DataField]
    public float VomitChance = 0.2f;
}
