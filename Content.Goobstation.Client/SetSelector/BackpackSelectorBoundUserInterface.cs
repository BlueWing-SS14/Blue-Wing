// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared.SetSelector;

namespace Content.Goobstation.Client.SetSelector;

/// <summary>
///     BW: the same choice of sets, for selectors that are bags and not devices.
/// </summary>
public sealed class BackpackSelectorBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private BackpackSelectorMenu? _window;

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<BackpackSelectorMenu>();
        _window.Title = EntMan.GetComponent<MetaDataComponent>(Owner).EntityName;
        _window.OnApprove += () => SendMessage(new SetSelectorApproveMessage());
        _window.OnSetChange += set => SendMessage(new SetSelectorChangeSetMessage(set));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is SetSelectorBoundUserInterfaceState current)
            _window?.UpdateState(current);
    }
}
