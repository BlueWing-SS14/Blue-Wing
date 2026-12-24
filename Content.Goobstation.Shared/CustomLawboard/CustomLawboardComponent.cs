// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Silicons.Laws;

namespace Content.Goobstation.Shared.CustomLawboard;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState(true)] // BW: the editor has to know what is really on the board
public sealed partial class CustomLawboardComponent : Component
{
    /// <summary>
    /// The laws of this custom lawboard.
    /// </summary>
    [AutoNetworkedField] // BW
    public List<SiliconLaw> Laws = new();
}
