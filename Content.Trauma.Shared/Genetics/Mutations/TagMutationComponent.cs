// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Tag;

namespace Content.Trauma.Shared.Genetics.Mutations;

/// <summary>
/// Adds or removes tags to the target mob.
/// </summary>
// BW start
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class TagMutationComponent : Component
{
    [DataField]
    public List<ProtoId<TagPrototype>> Added = new();

    [DataField]
    public List<ProtoId<TagPrototype>> Removed = new();

    [DataField, AutoNetworkedField]
    public List<ProtoId<TagPrototype>> ActuallyAdded = new();

    [DataField, AutoNetworkedField]
    public List<ProtoId<TagPrototype>> ActuallyRemoved = new();
}
// BW end
