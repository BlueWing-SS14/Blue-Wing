// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared.Genetics.Abilities;

/// <summary>
/// Adds permanetn status effects while this mutation is active.
/// </summary>
// BW start
[RegisterComponent, NetworkedComponent, Access(typeof(StatusEffectsMutationSystem))]
[AutoGenerateComponentState]
public sealed partial class StatusEffectsMutationComponent : Component
{
    [DataField(required: true), AutoNetworkedField]
    public List<EntProtoId> StatusEffects = default!;

    [DataField, AutoNetworkedField]
    public List<EntProtoId> AppliedStatusEffects = new();
}
// BW end
