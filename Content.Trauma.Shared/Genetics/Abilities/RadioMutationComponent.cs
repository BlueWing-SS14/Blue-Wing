// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Radio;

namespace Content.Trauma.Shared.Genetics.Abilities;

/// <summary>
/// Gives the mutated mob intrinsic radio channels.
/// </summary>
[RegisterComponent, NetworkedComponent, Access(typeof(RadioMutationSystem))]
[AutoGenerateComponentState]
public sealed partial class RadioMutationComponent : Component
{
    [DataField(required: true), AutoNetworkedField] // BW: networked so predicted adds and removes match the server
    public List<ProtoId<RadioChannelPrototype>> Channels = new();

    // BW start
    /// <summary>
    /// Active radio channels that were added and not already present.
    /// </summary>
    [DataField, AutoNetworkedField]
    public List<ProtoId<RadioChannelPrototype>> AddedActiveChannels = new();

    /// <summary>
    /// Transmitter channels that were added and not already present.
    /// </summary>
    [DataField, AutoNetworkedField]
    public List<ProtoId<RadioChannelPrototype>> AddedTransmitterChannels = new();

    [DataField, AutoNetworkedField]
    public bool AddedReceiver;

    [DataField, AutoNetworkedField]
    public bool AddedActive;

    [DataField, AutoNetworkedField]
    public bool AddedTransmitter;
    // BW end
}
