// SPDX-License-Identifier: AGPL-3.0-or-later


namespace Content.Trauma.Shared.Genetics.Mutations;

/// <summary>
/// Adds or removes components from the target mob when mutated and reverts it when removed.
/// </summary>
// BW start
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, Access(typeof(ComponentMutationSystem))]
public sealed partial class ComponentMutationComponent : Component
{
    /// <summary>
    /// Components added to the mutated entity when active.
    /// </summary>
    [DataField]
    public ComponentRegistry? Added;

    /// <summary>
    /// Components removed from the mutated entity when active.
    /// </summary>
    [DataField]
    public ComponentRegistry? Removed;

    [DataField, AutoNetworkedField]
    public List<string> ActuallyAdded = new();

    [DataField, AutoNetworkedField]
    public List<string> ActuallyRemoved = new();
}
// BW end
