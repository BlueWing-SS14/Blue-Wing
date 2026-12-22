// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Common.Patrons;

/// <summary>
/// Sent by the client to pick an OOC icon, or null to use the default one.
/// </summary>
[Serializable, NetSerializable]
public sealed class ChangePatronOocIconEvent : EntityEventArgs
{
    public ProtoId<OocIconPrototype>? Icon;
}
