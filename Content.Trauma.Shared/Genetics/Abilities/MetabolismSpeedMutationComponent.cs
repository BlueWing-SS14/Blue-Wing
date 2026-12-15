// SPDX-License-Identifier: AGPL-3.0-or-later


namespace Content.Trauma.Shared.Genetics.Abilities;

/// <summary>
/// Mutation component that increases mob's flat metabolism rate when active.
/// </summary>
// BW start: network the mutation bonus
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, Access(typeof(MetabolismSpeedMutationSystem))]
public sealed partial class MetabolismSpeedMutationComponent : Component
{
    [DataField(required: true), AutoNetworkedField]
    public float Bonus;
}
// BW end
