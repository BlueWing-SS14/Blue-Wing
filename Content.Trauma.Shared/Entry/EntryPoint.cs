// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.ContentPack;

namespace Content.Trauma.Shared.Entry;

public sealed partial class EntryPoint : GameShared
{
    // BW start
    /// <summary>
    /// Directories with prototypes that modify existing ones, in the order they are applied.
    /// </summary>
    public static readonly string[] PartialDirectories =
    [
        "/Prototypes/_Trauma/Partials",
        "/Prototypes/_BW/Partials",
    ];
    // BW end

    [Dependency] private IPrototypeManager _proto = default!;

    public override void PreInit()
    {
        Dependencies.InjectDependencies(this);
    }

    public override void Init()
    {
        for (var i = 0; i < PartialDirectories.Length; i++) // BW
        {
            _proto.PartialDirectory(new(PartialDirectories[i]), i + 1);
        }
    }
}
