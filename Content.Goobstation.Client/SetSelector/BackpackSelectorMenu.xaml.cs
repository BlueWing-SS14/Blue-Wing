// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client._BW.Thief;
using Content.Client.Stylesheets;
using Content.Client.UserInterface.Controls;
using Content.Goobstation.Shared.SetSelector;

namespace Content.Goobstation.Client.SetSelector;

/// <summary>
///     Pockets with kits, and a tag for every one that may be taken. Nothing here is electric.
/// </summary>
[GenerateTypedNameReferences]
public sealed partial class BackpackSelectorMenu : FancyWindow
{
    [Dependency] private IEntityManager _entities = default!;

    public event Action? OnApprove;
    public event Action<int>? OnSetChange;

    private readonly Dictionary<int, BackpackPocket> _pockets = new();

    public BackpackSelectorMenu()
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        ApproveButton.OnPressed += _ => OnApprove?.Invoke();
    }

    public void UpdateState(SetSelectorBoundUserInterfaceState state)
    {
        // Pockets stay between updates, so the list does not jump back to its top.
        if (!_pockets.Keys.SequenceEqual(state.Sets.Keys))
        {
            SetsGrid.RemoveAllChildren();
            _pockets.Clear();
            var sprites = _entities.System<SpriteSystem>();
            foreach (var (number, info) in state.Sets)
            {
                var pocket = new BackpackPocket(Loc.GetString(info.Name), Loc.GetString(info.Description), sprites.Frame0(info.Sprite)) { ToggleMode = true };
                pocket.OnPressed += _ => OnSetChange?.Invoke(number);
                _pockets[number] = pocket;
                SetsGrid.AddChild(pocket);
            }
        }

        var chosen = new List<string>();
        foreach (var (number, info) in state.Sets)
        {
            _pockets[number].Pressed = info.Selected;
            if (info.Selected)
                chosen.Add(Loc.GetString(info.Name));
        }

        // Nothing stops one from choosing too much, the zip just does not close.
        var tags = Math.Max(state.MaxSelectedSets, chosen.Count);
        while (Tags.ChildCount < tags)
        {
            Tags.AddChild(new BackpackTag());
        }

        while (Tags.ChildCount > tags)
        {
            Tags.RemoveChild(Tags.GetChild(tags));
        }

        for (var i = 0; i < tags; i++)
        {
            ((BackpackTag) Tags.GetChild(i)).SetName(i < chosen.Count ? chosen[i] : null, i >= state.MaxSelectedSets);
        }

        Description.SetMessage(Loc.GetString("set-selector-window-description", ("maxCount", state.MaxSelectedSets)).Replace('\n', ' '),
            defaultColor: DevicePalettes.Ink);
        ApproveButton.Disabled = chosen.Count != state.MaxSelectedSets;
    }
}
