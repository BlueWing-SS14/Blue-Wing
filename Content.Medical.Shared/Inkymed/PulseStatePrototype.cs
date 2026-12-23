// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Medical.Shared.Inkymed;

[Prototype]
public sealed partial class PulseStatePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public SpriteSpecifier Sprite { get; private set; } = default!;
}
