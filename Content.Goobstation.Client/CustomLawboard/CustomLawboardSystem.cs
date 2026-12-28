// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared.CustomLawboard;

namespace Content.Goobstation.Client.CustomLawboard;

public sealed partial class CustomLawboardSystem : SharedCustomLawboardSystem
{
    [Dependency] private SharedUserInterfaceSystem _ui = default!;

    // BW
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<CustomLawboardComponent, AfterAutoHandleStateEvent>((uid, comp, ref _) => DirtyUI(uid, comp));
    }

    protected override void DirtyUI(EntityUid uid, CustomLawboardComponent? customLawboard, UserInterfaceComponent? ui = null)
    {
        if (_ui.TryGetOpenUi<CustomLawboardBoundInterface>(uid, CustomLawboardUiKey.Key, out var bui))
        {
            bui.Update();
        }
    }
}
